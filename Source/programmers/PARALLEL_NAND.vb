'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.ECC_LIB
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class PNAND_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Property MyFlashDevice As P_NAND
    Public Property MyFlashStatus As DeviceStatus = DeviceStatus.NotDetected
    Public Property ONFI As NAND_ONFI
    Public Property MyAdapter As MEM_PROTOCOL 'This is the kind of socket adapter connected and the mode it is in
    Public Property MemoryArea As FlashArea = FlashArea.NAND_ALL

    Private FLASH_IDENT As FlashDetectResult

    Public Event PrintConsole(msg As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Public WithEvents BlockManager As NAND_BLOCK_IF = Nothing
    Public Property UseRBx As Boolean = True
    Public Property Clock As NandMemSpeed = NandMemSpeed._10MHz
    Public Property PreserveAreas As Boolean = True
    Public Property BadBlockMode As BadBlockMarker = BadBlockMarker.Disabled
    Public Property ChipSelect As Integer = 0 'CE0/CE1/CE2/CE4
    Private Property LIMIT_XPORT_TO_4GB As Boolean = True 'Set this to false to access very large devices

    Public ECC_ENG As ECC_Engine

    Sub New(fc_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = fc_if
        Me.FCUSB_USB = usb_if
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        MyFlashDevice = Nothing
        Me.ONFI = Nothing
        If DetectFlashDevice() Then
            Dim chip_id_str As String = Hex(FLASH_IDENT.MFG).PadLeft(2, "0"c) & Hex(FLASH_IDENT.PART).PadLeft(8, "0"c)
            Dim connected_to_flash = FCUSB_IF.GetResourceString("ext_connected_chipid", "Connected to Flash (CHIP ID: 0x{0})")
            FCUSB_IF.PrintConsole(String.Format(connected_to_flash, chip_id_str))
            If (FCUSB_USB.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
                If (FLASH_IDENT.ID1 >> 8 = 255) Then FLASH_IDENT.ID1 = (FLASH_IDENT.ID1 And 255US)
            End If
            Dim device_matches() As Device = FCUSB_IF.MyDatabase.FindDevices(FLASH_IDENT, MemoryType.PARALLEL_NAND)
            Me.ONFI = New NAND_ONFI(NAND_GetONFITable())
            If Me.ONFI Is Nothing OrElse (Not Me.ONFI.IS_VALID) Then
                FCUSB_IF.PrintConsole("NAND device failed to load ONFI table")
            End If
            If (device_matches IsNot Nothing AndAlso device_matches.Count > 0) Then
                MyFlashDevice_SelectBest(device_matches)
                Dim flash_detected = FCUSB_IF.GetResourceString("flash_detected", "Flash detected: {0} ({1} bytes)")
                Dim prog_mode = FCUSB_IF.GetResourceString("ext_prog_mode", "Programming mode: Parallel I/O")
                FCUSB_IF.PrintConsole(String.Format(flash_detected, MyFlashDevice.NAME, Format(MyFlashDevice.FLASH_SIZE, "#,###")))
                FCUSB_IF.PrintConsole(prog_mode)
                PrintPageAndBlockInformation()
                Dim dev_interface = FCUSB_IF.GetResourceString("ext_device_interface", "Device interface")
                If MyFlashDevice.IFACE = VCC_IF.X8_3V Then
                    FCUSB_IF.PrintConsole(dev_interface & ": NAND (X8 3.3V)")
                ElseIf MyFlashDevice.IFACE = VCC_IF.X8_1V8 Then
                    FCUSB_IF.PrintConsole(dev_interface & ": NAND (X8 1.8V)")
                ElseIf MyFlashDevice.IFACE = VCC_IF.X16_3V Then
                    FCUSB_IF.PrintConsole(dev_interface & ": NAND (X16 3.3V)")
                ElseIf MyFlashDevice.IFACE = VCC_IF.X16_1V8 Then
                    FCUSB_IF.PrintConsole(dev_interface & ": NAND (X16 1.8V)")
                End If
                If (FCUSB_USB.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
                    If (Not MyFlashDevice.IFACE = VCC_IF.X8_3V) Then
                        FCUSB_IF.PrintConsole("This NAND device is not compatible with this programmer")
                        Me.MyFlashStatus = DeviceStatus.NotCompatible
                        Return False
                    End If
                End If
                If MyFlashDevice.IFACE = VCC_IF.X16_3V Or MyFlashDevice.IFACE = VCC_IF.X16_1V8 Then
                    FCUSB_IF.PrintConsole("NAND interface changed to X16")
                    EXPIO_SETUP_USB(MEM_PROTOCOL.NAND_X16_ASYNC)
                    Me.MyAdapter = MEM_PROTOCOL.NAND_X16_ASYNC
                End If
                If Me.LIMIT_XPORT_TO_4GB Then
                    If (MyFlashDevice.FLASH_SIZE > Gb004) Then
                        If (FCUSB_USB.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
                            FCUSB_IF.PrintConsole("XPORT is not compatible with NAND Flash larger than 4Gbit")
                            FCUSB_IF.PrintConsole("Please upgrade to Mach1")
                            Me.MyFlashStatus = DeviceStatus.NotCompatible
                            Return False
                        End If
                    End If
                End If
                FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.NAND_SETTYPE, Nothing, CUInt(MyFlashDevice.ADDRESS_SCHEME))
                If Not Me.UseRBx Then
                    FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_MODE_DELAY, Nothing, CUInt(MFP_DELAY.NAND_SR))
                End If
                BlockManager = New NAND_BLOCK_IF(MyFlashDevice)
                If (Me.BadBlockMode = BadBlockMarker.Disabled) Then
                    Dim nand_blk_disabled = FCUSB_IF.GetResourceString("nand_block_manager_disabled", "NAND block manager disabled")
                    FCUSB_IF.PrintConsole(nand_blk_disabled)
                Else
                    Dim nand_mem_detected = FCUSB_IF.GetResourceString("nand_mem_device_detected", "NAND memory device detected, loading valid memory map")
                    Dim nand_mem_loaded = FCUSB_IF.GetResourceString("nand_mem_map_loading", "Loading NAND memory map for valid memory")
                    FCUSB_IF.SetStatus(nand_mem_detected)
                    FCUSB_IF.PrintConsole(nand_mem_loaded)
                    BlockManager.EnableBlockManager(Me.BadBlockMode)
                    Dim TotalBadBlocks As Integer = (MyFlashDevice.BLOCK_COUNT - BlockManager.VALID_BLOCKS)
                    Dim nand_mem_complete = FCUSB_IF.GetResourceString("nand_mem_map_complete", "NAND memory map complete: {0} pages available for access")
                    FCUSB_IF.PrintConsole(String.Format("Total bad blocks: {0}", TotalBadBlocks))
                    FCUSB_IF.PrintConsole(String.Format(nand_mem_complete, Format(BlockManager.MAPPED_PAGES, "#,###")))
                End If
                Utilities.Sleep(10) 'We need to wait here (device is being configured)
                Me.MyFlashStatus = DeviceStatus.Supported
                Return True
            Else
                MyFlashDevice = Nothing
                Me.MyFlashStatus = DeviceStatus.NotSupported
            End If
        Else
            Me.MyFlashStatus = DeviceStatus.NotDetected
        End If
        Return False
    End Function

    Public Sub ECC_Init(mem_dev As MemoryDeviceUSB)
        If NAND_ECC_CFG Is Nothing Then Exit Sub
        If Not ECC_DLL_Loaded Then Exit Sub
        Dim PNAND_IF As PNAND_Programmer = CType(mem_dev, PNAND_Programmer)
        Dim page_size As UInt16 = 0
        Dim spare_size As UInt16 = 0
        PNAND_IF.ECC_ENG = Nothing
        page_size = PNAND_IF.MyFlashDevice.PAGE_SIZE
        spare_size = PNAND_IF.MyFlashDevice.PAGE_EXT

        RaiseEvent PrintConsole("ECC Feature is enabled")
        Dim SelectedProfile As ECC_Configuration_Entry = Nothing
        For i = 0 To NAND_ECC_CFG.Length - 1
            If NAND_ECC_CFG(i).Selected Then
                SelectedProfile = NAND_ECC_CFG(i)
                RaiseEvent PrintConsole("Using profile found at index " & (i + 1).ToString)
                Exit For
            End If
        Next
        If (SelectedProfile IsNot Nothing) Then
            Dim total = SelectedProfile.GetTotalSize(page_size)
            Dim ecc_size = SelectedProfile.GetEccSize()
            RaiseEvent PrintConsole(String.Format("Selected profile generates {0} bytes per chunk; total {1} bytes per spare area", ecc_size, total))
            If SelectedProfile.IsValid(page_size, spare_size) Then
                Dim new_ecc As ECC_Engine = New ECC_Engine(SelectedProfile.Algorithm, SelectedProfile.ChunkSize, SelectedProfile.BitError, SelectedProfile.RsSymSize)
                new_ecc.REVERSE_ARRAY = SelectedProfile.ECC_Reverse
                new_ecc.InitialOffset = SelectedProfile.InitialOffset
                new_ecc.Spacing = SelectedProfile.Spacing
                If PNAND_IF IsNot Nothing Then PNAND_IF.ECC_ENG = new_ecc
                RaiseEvent PrintConsole("Profile selected is compatible and active")
            Else
                RaiseEvent PrintConsole("Profile selected is not compatible for this NAND device")
            End If
        Else
            RaiseEvent PrintConsole("No profiles are currently selected")
        End If
    End Sub

    'Issues NAND command 0xEE and retrieves the value at the given Feature Address
    Public Function NAND_GetFeature(feat_addr As Byte) As Byte
        Dim FEAT_TABLE(3) As Byte
        FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.NAND_GETFEAT, FEAT_TABLE, feat_addr)
        Return FEAT_TABLE(0)
    End Function

    Public Function NAND_SetFeature(feat_addr As Byte, value As Byte) As Boolean
        Dim FEAT_TABLE(3) As Byte
        FEAT_TABLE(0) = value
        Return FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.NAND_SETFEAT, FEAT_TABLE, CUInt(feat_addr))
    End Function

    Private Sub MyFlashDevice_SelectBest(device_matches() As Device)
        If device_matches.Length = 1 Then
            MyFlashDevice = CType(device_matches(0), P_NAND)
            Exit Sub
        End If
        If Me.ONFI.IS_VALID Then
            For i = 0 To device_matches.Count - 1
                Dim PART As String = device_matches(i).NAME.ToUpper
                If PART.IndexOf(" ") > 0 Then PART = PART.Substring(PART.IndexOf(" ") + 1)
                If PART.Equals(Me.ONFI.DEVICE_MODEL) Then
                    MyFlashDevice = CType(device_matches(i), P_NAND) : Exit Sub
                End If
            Next
        End If
        If MyFlashDevice Is Nothing Then MyFlashDevice = CType(device_matches(0), P_NAND)
    End Sub

    Private Sub PrintPageAndBlockInformation()
        Dim page_info As String = "Page Information: {0} total pages; {1} bytes per page; {2} bytes extended size"
        Dim block_info As String = "Block Information: {0} total blocks; {1} bytes per block"

        Dim page_count = Me.MyFlashDevice.PAGE_COUNT
        Dim page_count_str = page_count.ToString("#,###")
        Dim page_size_str = Me.MyFlashDevice.PAGE_SIZE.ToString("#,###")
        Dim page_ext_str = Me.MyFlashDevice.PAGE_EXT.ToString("#,###")
        Dim block_count_str = Me.MyFlashDevice.BLOCK_COUNT.ToString("#,###")
        Dim block_size_str = Me.MyFlashDevice.Block_Size.ToString("#,###")

        FCUSB_IF.PrintConsole(String.Format(page_info, page_count_str, page_size_str, page_ext_str))
        FCUSB_IF.PrintConsole(String.Format(block_info, block_count_str, block_size_str))
    End Sub

    Private Function NAND_GetSR() As Byte
        Dim result_data(0) As Byte
        Dim result As Boolean = FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.NAND_SR, result_data)
        Return result_data(0) 'E0 11100000
    End Function

    Private Function NAND_GetONFITable() As Byte()
        Dim onfi(255) As Byte
        If FCUSB_USB.USB_SETUP_BULKIN(USBREQ.NAND_ONFI, Nothing, onfi, 0) Then
            Return onfi
        End If
        Return Nothing
    End Function

    Private Function DetectFlashDevice() As Boolean
        Dim detected_device = FCUSB_IF.GetResourceString("ext_detecting_device", "Attempting to automatically detect Flash device")
        FCUSB_IF.PrintConsole(detected_device) 'Attempting to automatically detect Flash device
        Dim LAST_DETECT As FlashDetectResult = Nothing
        LAST_DETECT.MFG = 0
        Me.FLASH_IDENT = DetectFlash(MEM_PROTOCOL.NAND_X8_ASYNC) 'X16 and X8 are detected with X8
        If Me.FLASH_IDENT.Successful Then
            Dim d() As Device = FCUSB_IF.MyDatabase.FindDevices(Me.FLASH_IDENT, MemoryType.PARALLEL_NAND)
            If (d.Count > 0) Then
                Dim dev_detected = FCUSB_IF.GetResourceString("ext_device_detected", "Successfully detected device in {0} mode")
                FCUSB_IF.PrintConsole(String.Format(dev_detected, "NAND"))
                MyAdapter = MEM_PROTOCOL.NAND_X8_ASYNC
                Return True
            Else
                LAST_DETECT = Me.FLASH_IDENT
            End If
        End If
        If (Not LAST_DETECT.MFG = 0) Then
            Me.FLASH_IDENT = LAST_DETECT
            Return True 'Found, but not in library
        End If
        Return False 'No devices detected
    End Function

    Private Function DetectFlash(mode As MEM_PROTOCOL) As FlashDetectResult
        Dim mode_name As String = ""
        Dim ident_data(7) As Byte '8 bytes total
        Dim result As FlashDetectResult = Nothing
        Select Case mode
            Case MEM_PROTOCOL.NAND_X8_ASYNC
                mode_name = "NAND X8 ASYNC"
                EXPIO_SETUP_USB(MEM_PROTOCOL.NAND_X8_ASYNC)
                result = EXPIO_DetectNAND()
            Case Else
                Return Nothing
        End Select
        If result.Successful Then
            Dim part As UInt32 = (CUInt(result.ID1) << 16) Or (result.ID2)
            Dim chip_id_str As String = Hex(result.MFG).PadLeft(2, "0"c) & Hex(part).PadLeft(8, "0"c)
            FCUSB_IF.PrintConsole("Mode " & mode_name & " returned ident code: 0x" & chip_id_str)
        End If
        Return result
    End Function

    Private Function EXPIO_DetectNAND() As FlashDetectResult
        Dim ident_data(15) As Byte
        If FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_RDID, ident_data) Then
            Return GetFlashResult(ident_data)
        Else
            FCUSB_IF.PrintConsole("Error detecting NAND device")
            Return Nothing
        End If
    End Function

    Public Sub NAND_ReadPages(page_addr As Integer, page_offset As UInt16, data_count As Integer, memory_area As FlashArea, ByRef data() As Byte) Handles BlockManager.ReadPages
        data = PageRead_Physical(page_addr, page_offset, data_count, memory_area)
    End Sub


#Region "EXPIO SETUP"

    Private Enum E_BUS_WIDTH 'Number of bits transfered per operation
        X0 = 0 'Default
        X8 = 8
        X16 = 16
    End Enum

    Private Property CURRENT_BUS_WIDTH As E_BUS_WIDTH = E_BUS_WIDTH.X0

    Private Function EXPIO_SETUP_USB(mode As MEM_PROTOCOL) As Boolean
        Try
            Dim result_data(0) As Byte
            Dim setup_data As UInt32 = CUInt(mode)
            Dim chip_select As UInt32 = CUInt(Me.ChipSelect)
            If FCUSB_USB.HWBOARD = FCUSB_BOARD.Mach1 Then
                If mode = MEM_PROTOCOL.NAND_X16_ASYNC Then
                    setup_data = (chip_select << 24) Or (CUInt(Me.Clock) << 16) Or CUInt(mode)
                    FCUSB_IF.PrintConsole("NAND clock speed set to: " & FlashcatSettings.NandMemSpeedToString(Me.Clock))
                ElseIf mode = MEM_PROTOCOL.NAND_X8_ASYNC Then
                    setup_data = (chip_select << 24) Or (CUInt(Me.Clock) << 16) Or CUInt(mode)
                    FCUSB_IF.PrintConsole("NAND clock speed set to: " & FlashcatSettings.NandMemSpeedToString(Me.Clock))
                End If
            End If
            Dim result As Boolean = FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_INIT, result_data, setup_data)
            If Not result Then Return False
            If (result_data(0) = &H17) Then 'Extension port returns 0x17 if it can communicate with the MCP23S17
                Threading.Thread.Sleep(50) 'Give the USB time to change modes
                If (mode = MEM_PROTOCOL.NAND_X8_ASYNC) Then
                    Me.CURRENT_BUS_WIDTH = E_BUS_WIDTH.X8
                ElseIf (mode = MEM_PROTOCOL.NAND_X16_ASYNC) Then
                    Me.CURRENT_BUS_WIDTH = E_BUS_WIDTH.X16
                End If
                Return True 'Communication successful
            Else
                Return False
            End If
        Catch ex As Exception
            Return False
        End Try
    End Function

#End Region

#Region "Public Interface"
    Private MEMORY_AREA_ERASED() As Byte 'Preserved memory area

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return MyFlashDevice
        End Get
    End Property

    Public ReadOnly Property DeviceName() As String Implements MemoryDeviceUSB.DeviceName
        Get
            Select Case Me.MyFlashStatus
                Case DeviceStatus.Supported
                    Return MyFlashDevice.NAME
                Case DeviceStatus.NotSupported
                    Return (MyFlashDevice.MFG_CODE).ToString("X").PadLeft(2, "0"c) & " " & (MyFlashDevice.ID1).ToString("X").PadLeft(2, "0"c)
                Case Else
                    Dim no_flash_detected = FCUSB_IF.GetResourceString("no_flash_detected", "No Flash Detected")
                    Return no_flash_detected
            End Select
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Dim available_pages As Long = CLng(Me.BlockManager.MAPPED_PAGES)
            If Me.MemoryArea = FlashArea.Main Then
                Return (available_pages * MyFlashDevice.PAGE_SIZE)
            ElseIf Me.MemoryArea = FlashArea.NAND_OOB Then
                Return (available_pages * MyFlashDevice.PAGE_EXT)
            ElseIf Me.MemoryArea = FlashArea.NAND_ALL Then
                Return (available_pages * (MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT))
            Else
                Return 0
            End If
        End Get
    End Property

    Public Function ReadData(logical_address As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Dim page_addr As Integer  'This is the page address
        Dim page_offset As UInt16 'this is the start offset within the page
        Dim page_size As UInt16
        If (Me.MemoryArea = FlashArea.Main) Then
            page_addr = CInt(logical_address \ MyFlashDevice.PAGE_SIZE)
            page_size = MyFlashDevice.PAGE_SIZE
            Dim page_lng As Long = logical_address - (CLng(page_addr) * CLng(MyFlashDevice.PAGE_SIZE))
            page_offset = CUShort(page_lng)
        ElseIf (Me.MemoryArea = FlashArea.NAND_OOB) Then
            page_addr = CInt(logical_address \ MyFlashDevice.PAGE_EXT)
            Dim page_lng As Long = logical_address - (CLng(page_addr) * CLng(MyFlashDevice.PAGE_EXT))
            page_offset = CUShort(page_lng)
            page_size = MyFlashDevice.PAGE_EXT
        ElseIf (Me.MemoryArea = FlashArea.NAND_ALL) Then   'we need to adjust large address to logical address
            Dim full_page_size As Long = (MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT)
            page_addr = CInt(logical_address \ full_page_size)
            Dim page_lng As Long = logical_address - (CLng(page_addr) * CLng(full_page_size))
            page_offset = CUShort(page_lng)
            page_size = MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT
        End If
        'The following code is so we can read past invalid blocks
        Dim pages_per_block As UInt16 = MyFlashDevice.PAGE_COUNT
        Dim data_out(data_count - 1) As Byte
        Dim data_ptr As Integer = 0
        Do While (data_count > 0)
            Dim pages_left As Integer = (pages_per_block - (page_addr Mod pages_per_block))
            Dim bytes_left_in_block As Integer = (pages_left * page_size) - page_offset
            Dim packet_size As Integer = Math.Min(bytes_left_in_block, data_count)
            Dim page_addr_phy As Integer = Me.BlockManager.GetPhysical(page_addr)
            Dim data() As Byte = ReadBulk(page_addr_phy, page_offset, packet_size, Me.MemoryArea)
            If data Is Nothing Then Return Nothing
            Array.Copy(data, 0, data_out, data_ptr, data.Length)
            data_ptr += packet_size
            data_count -= packet_size
            page_addr += CInt(Math.Ceiling(bytes_left_in_block / page_size))
            page_offset = 0
        Loop
        Return data_out
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Dim page_logical As Integer = CInt(MyFlashDevice.PAGE_COUNT) * sector_index
        Dim page_addr_phy As Integer = Me.BlockManager.GetPhysical(page_logical)
        MEMORY_AREA_ERASED = Nothing
        If Me.PreserveAreas AndAlso Not Me.MemoryArea = FlashArea.NAND_ALL Then
            If Me.MemoryArea = FlashArea.Main Then
                Dim mem_size As Integer = CInt(MyFlashDevice.PAGE_COUNT) * MyFlashDevice.PAGE_EXT
                MEMORY_AREA_ERASED = PageRead_Physical(page_addr_phy, 0, mem_size, FlashArea.NAND_OOB)
            ElseIf Me.MemoryArea = FlashArea.NAND_OOB Then
                Dim mem_size As Integer = CInt(MyFlashDevice.PAGE_COUNT) * MyFlashDevice.PAGE_SIZE
                MEMORY_AREA_ERASED = PageRead_Physical(page_addr_phy, 0, mem_size, FlashArea.Main)
            End If
        End If
        If Not SectorErase_Physical(page_addr_phy) Then Return False
        WaitUntilReady()
        Return True
    End Function

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_WAIT, {0, 0, 0, 0, 0})
        FCUSB_USB.USB_WaitForComplete() 'Checks for WAIT flag to clear
    End Sub

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Dim base_addr As Long = 0
        If sector_index > 0 Then
            For i As Integer = 0 To sector_index - 1
                base_addr += CLng(SectorSize(i))
            Next
        End If
        Return base_addr
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Dim logical_address As Long = Me.SectorFind(sector_index)
        Return WriteData(logical_address, data, Params)
    End Function

    Public Function WriteData(logical_address As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Dim page_addr As Integer = FCUSB_IF.NAND_LayoutTool.GetNandPageAddress(MyFlashDevice, logical_address, Me.MemoryArea)
        Return WritePages_Logical(page_addr, data_to_write, Me.MemoryArea)
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return MyFlashDevice.BLOCK_COUNT
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        For sector_index As Integer = 0 To Me.BlockManager.VALID_BLOCKS - 1
            If (Not SectorErase(sector_index)) Then
                Dim erase_failed = FCUSB_IF.GetResourceString("nand_erase_failed", "Error while erasing NAND flash device")
                FCUSB_IF.PrintConsole(erase_failed)
                Return False
            End If
            If (sector_index Mod 10 = 0) Then 'Every 10 blocks, update progress bar
                Dim Percent As Integer = CInt(Math.Round((sector_index / MyFlashDevice.BLOCK_COUNT) * 100))
                RaiseEvent SetProgress(Percent)
            End If
        Next
        RaiseEvent SetProgress(0)
        Dim erase_successful = FCUSB_IF.GetResourceString("nand_erase_successful", "Successfully erased NAND Flash device")
        FCUSB_IF.PrintConsole(erase_successful)
        Return True
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        If Not MyFlashStatus = USB.DeviceStatus.Supported Then Return 0
        Select Case Me.MemoryArea
            Case FlashArea.Main
                Return (CInt(MyFlashDevice.PAGE_COUNT) * MyFlashDevice.PAGE_SIZE)
            Case FlashArea.NAND_OOB
                Return (CInt(MyFlashDevice.PAGE_COUNT) * MyFlashDevice.PAGE_EXT)
            Case FlashArea.NAND_ALL
                Return (CInt(MyFlashDevice.PAGE_COUNT) * (MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT))
        End Select
        Return 0
    End Function

#End Region

    Public Function WritePages_Logical(page_index As Integer, data_to_write() As Byte, memory_area As FlashArea) As Boolean
        Dim page_addr As Integer = Me.BlockManager.GetPhysical(page_index) 'Adjusts the page to point to a valid page
        Dim result As Boolean = WritePages_Physical(page_addr, data_to_write, memory_area)
        FCUSB_USB.USB_WaitForComplete()
        Return result
    End Function

    Public Function WritePages_Physical(page_index As Integer, data_to_write() As Byte, memory_area As FlashArea) As Boolean
        Dim main_data() As Byte = Nothing
        Dim oob_data() As Byte = Nothing
        Dim WriteResult As Boolean
        If memory_area = FlashArea.Main Then
            main_data = data_to_write
            oob_data = Me.MEMORY_AREA_ERASED
        ElseIf memory_area = FlashArea.NAND_OOB Then
            main_data = Me.MEMORY_AREA_ERASED
            oob_data = data_to_write
        ElseIf memory_area = FlashArea.NAND_ALL Then
            main_data = data_to_write
        End If
        Me.MEMORY_AREA_ERASED = Nothing
        WriteResult = WriteBulk(page_index, main_data, oob_data, memory_area)
        If Not WriteResult Then Return False
        Utilities.Sleep(10)
        WaitUntilReady()
        Return WriteResult
    End Function

    Public Function WritePage(page_index As Integer, data_out() As Byte, memory_area As FlashArea, Optional page_offset As Integer = 0) As Boolean
        Try
            Dim setup() As Byte = SetupPacket_NAND(page_index, CUShort(page_offset), data_out.Length, memory_area)
            Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.EXPIO_WRITEDATA, setup, data_out, 1)
            If Not result Then Return Nothing
            FCUSB_USB.USB_WaitForComplete()
            Return result
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function SectorErase_Physical(phy_page_index As Integer) As Boolean
        Dim erase_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_SECTORERASE, Nothing, CUInt(phy_page_index))
        If MyFlashDevice.ADDRESS_SCHEME = P_NAND.PAGE_TYPE.SMALL Then
            Utilities.Sleep(250) 'Micron NAND legacy delay (was 200), always wait! Just to be sure.
        Else
            Utilities.Sleep(50) 'Normal delay
        End If
        Return erase_result
    End Function

    Public Function PageRead_Physical(phy_page_index As Integer, page_offset As UInt16, count As Integer, memory_area As FlashArea) As Byte()
        Return ReadBulk(phy_page_index, page_offset, count, memory_area)
    End Function

    Private Function ReadBulk(phy_page_index As Integer, page_offset As UInt16, count As Integer, memory_area As FlashArea) As Byte()
        Try
            Dim NAND_PACKET As UInt32 = 1
            Dim result As Boolean
            If ECC_ENG IsNot Nothing AndAlso (memory_area = FlashArea.Main) Then 'We need to auto-correct data uisng ECC
                Dim page_count As Integer = CInt(Math.Ceiling((count + page_offset) / MyFlashDevice.PAGE_SIZE)) 'Number of complete pages and OOB to read and correct
                Dim total_main_bytes As Integer = (page_count * MyFlashDevice.PAGE_SIZE)
                Dim total_oob_bytes As Integer = (page_count * MyFlashDevice.PAGE_EXT)
                Dim main_area_data(total_main_bytes - 1) As Byte 'Data from the main page
                Dim setup_data() As Byte = SetupPacket_NAND(phy_page_index, 0, main_area_data.Length, FlashArea.Main)
                result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, main_area_data, NAND_PACKET)
                If Not result Then Return Nothing
                Dim oob_area_data(total_oob_bytes - 1) As Byte 'Data from the spare page, containing flags, metadata and ecc data
                setup_data = SetupPacket_NAND(phy_page_index, 0, oob_area_data.Length, FlashArea.NAND_OOB)
                result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, oob_area_data, NAND_PACKET)
                If Not result Then Return Nothing
                Dim ecc_result = ECC_ENG.ReadData(main_area_data, MyFlashDevice.PAGE_SIZE, oob_area_data, MyFlashDevice.PAGE_EXT)
                If (ecc_result = ECC_DECODE_RESULT.Uncorractable) Then
                    Dim logical_addr As Long = (phy_page_index * CLng(MyFlashDevice.PAGE_SIZE)) + page_offset
                    Dim addr_with_page = logical_addr + (ECC_ENG.LastPageIndex * MyFlashDevice.PAGE_SIZE)
                    FCUSB_IF.PrintConsole("ECC uncorrectable data at: 0x" & addr_with_page.ToString("X").PadLeft(8, "0"c))
                End If
                Dim data_out(count - 1) As Byte 'This is the data the user requested
                Array.Copy(main_area_data, page_offset, data_out, 0, data_out.Length)
                Return data_out
            Else 'Normal read from device
                Dim data_out(count - 1) As Byte 'Bytes we want to read
                Dim setup_data() As Byte = SetupPacket_NAND(phy_page_index, page_offset, count, memory_area)
                result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, data_out, NAND_PACKET)
                If Not result Then Return Nothing
                Return data_out
            End If
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Function WriteBulk(page_addr As Integer, main_data() As Byte, oob_data() As Byte, memory_area As FlashArea) As Boolean
        Try
            If main_data Is Nothing And oob_data Is Nothing Then Return False
            Dim page_size_tot As UInt16 = (MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT)
            Dim page_aligned() As Byte = Nothing
            If memory_area = FlashArea.NAND_ALL Then 'Ignore OOB/SPARE
                oob_data = Nothing
                Dim total_pages As Integer = CInt(Math.Ceiling(main_data.Length / page_size_tot))
                ReDim page_aligned((total_pages * page_size_tot) - 1)
                For i = 0 To page_aligned.Length - 1 : page_aligned(i) = 255 : Next
                Array.Copy(main_data, 0, page_aligned, 0, main_data.Length)
            ElseIf memory_area = FlashArea.Main Then
                If ECC_ENG IsNot Nothing Then
                    If oob_data Is Nothing Then
                        ReDim oob_data((MyFlashDevice.PAGE_COUNT * MyFlashDevice.PAGE_EXT) - 1)
                        Utilities.FillByteArray(oob_data, 255)
                    End If
                    ECC_ENG.WriteData(main_data, MyFlashDevice.PAGE_SIZE, oob_data, MyFlashDevice.PAGE_EXT)
                End If
                page_aligned = FCUSB_IF.NAND_LayoutTool.CreatePageAligned(MyFlashDevice, main_data, oob_data)
            ElseIf memory_area = FlashArea.NAND_OOB Then
                page_aligned = FCUSB_IF.NAND_LayoutTool.CreatePageAligned(MyFlashDevice, main_data, oob_data)
            End If
            Dim pages_to_write As Integer = (page_aligned.Length \ page_size_tot)
            Dim array_ptr As Integer = 0
            Do Until pages_to_write = 0
                Dim page_count_max As UInt16 = GetMaxPacketCount(MyFlashDevice.PAGE_SIZE)
                Dim page_count As UInt16 = CUShort(Math.Min(page_count_max, pages_to_write))
                Dim packet((page_count * page_size_tot) - 1) As Byte
                Array.Copy(page_aligned, array_ptr, packet, 0, packet.Length)
                array_ptr += packet.Length
                Dim setup() As Byte = SetupPacket_NAND(page_addr, 0, packet.Length, FlashArea.NAND_ALL) 'We will write the entire page
                Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.EXPIO_WRITEDATA, setup, packet, 1)
                If Not result Then Return Nothing
                FCUSB_USB.USB_WaitForComplete()
                page_addr += page_count
                pages_to_write -= page_count
            Loop
            Return True
        Catch ex As Exception
        End Try
        Return False
    End Function
    'Returns the max number of pages the hardware can support via bulk write
    Private Function GetMaxPacketCount(PageSize As UInt16) As UInt16
        Dim page_count_max As UInt16 = 0 'Number of total pages to write per operation
        If PageSize = 512 Then
            page_count_max = 8
        ElseIf PageSize = 2048 Then
            page_count_max = 4
        ElseIf PageSize = 4096 Then
            page_count_max = 2
        ElseIf PageSize = 8192 Then
            page_count_max = 1
        End If
        Return page_count_max
    End Function

    Private Function SetupPacket_NAND(page_addr As Integer, page_offset As UInt16, transfer_size As Integer, memory_area As FlashArea) As Byte()
        Dim nand_layout As NAND_LAYOUT_TOOL.NANDLAYOUT_STRUCTURE = FCUSB_IF.NAND_LayoutTool.GetStructure(MyFlashDevice)
        Dim TX_NAND_ADDRSIZE As Byte 'Number of bytes the address command table uses
        If (MyFlashDevice.PAGE_SIZE = 512) Then 'Small page
            If (MyFlashDevice.FLASH_SIZE > Mb256) Then
                TX_NAND_ADDRSIZE = 4
            Else
                TX_NAND_ADDRSIZE = 3
            End If
        Else
            If MyFlashDevice.FLASH_SIZE < Gb002 Then
                TX_NAND_ADDRSIZE = 4 '<=1Gbit
            Else
                TX_NAND_ADDRSIZE = 5 '2Gbit+
            End If
        End If
        Dim setup_data(19) As Byte '22 bytes total
        setup_data(0) = CByte(page_addr And 255)
        setup_data(1) = CByte((page_addr >> 8) And 255)
        setup_data(2) = CByte((page_addr >> 16) And 255)
        setup_data(3) = CByte((page_addr >> 24) And 255)
        setup_data(4) = CByte(transfer_size And 255)
        setup_data(5) = CByte((transfer_size >> 8) And 255)
        setup_data(6) = CByte((transfer_size >> 16) And 255)
        setup_data(7) = CByte((transfer_size >> 24) And 255)
        setup_data(8) = CByte(page_offset And 255)
        setup_data(9) = CByte((page_offset >> 8) And 255)
        setup_data(10) = CByte(MyFlashDevice.PAGE_SIZE And 255)
        setup_data(11) = CByte((MyFlashDevice.PAGE_SIZE >> 8) And 255)
        setup_data(12) = CByte(MyFlashDevice.PAGE_EXT And 255)
        setup_data(13) = CByte((MyFlashDevice.PAGE_EXT >> 8) And 255)
        setup_data(14) = CByte(nand_layout.Layout_Main And 255)
        setup_data(15) = CByte((nand_layout.Layout_Main >> 8) And 255)
        setup_data(16) = CByte(nand_layout.Layout_Spare And 255)
        setup_data(17) = CByte((nand_layout.Layout_Spare >> 8) And 255)
        setup_data(18) = TX_NAND_ADDRSIZE
        setup_data(19) = memory_area 'Area (0=main,1=spare,2=all), note: all ignores layout settings
        Return setup_data
    End Function

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return Me.MyFlashDevice.ERASE_REQUIRED
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return MyFlashDevice.PAGE_SIZE
    End Function

    Public Function ReadOTP() As Byte()
        'Used by S34ML01G2 S34ML02G2 S34ML04G2
        Dim OTP_Size As Integer = (MyFlashDevice.PAGE_SIZE + MyFlashDevice.PAGE_EXT) * 64 '64 pages are in the OTP
        Dim OTP_DATA() As Byte
        Dim cmd_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.NAND_OTP, Nothing, 2)
        If Not cmd_result Then Return Nothing
        Utilities.Sleep(100)
        OTP_DATA = ReadBulk(0, 0, OTP_Size, FlashArea.NAND_ALL)
        cmd_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.NAND_OTP, Nothing, 1)  'Exit OTP mode
        If Not cmd_result Then Return Nothing
        Return OTP_DATA
    End Function



End Class
