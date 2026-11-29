'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class EMMC_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Property MyFlashDevice As EMMCFLASH  'Contains the definition for the parallel mode device that is connected
    Public Property MyFlashStatus As DeviceStatus = DeviceStatus.NotDetected
    Private Property MyBusWidth As EMMC_BUS_WIDTH = EMMC_BUS_WIDTH.NotDetected
    Public Property MemoryArea As FlashArea = FlashArea.Main

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Private REG_CSD() As Byte
    Private REG_XCSD() As Byte
    Private GROUP_SIZE As Int32 = &H80000
    Private ECSD_BOOT_SIZE_MULT As Byte = 0 'Boot partition size (ECSD [226])
    Public PRODUCT_REVISION As Byte

    Public ReadOnly Property BOOT_SIZE As Integer
        Get
            Return (CInt(Me.ECSD_BOOT_SIZE_MULT) * (128 * 1024))
        End Get
    End Property

    Sub New(parent_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = parent_if
        Me.FCUSB_USB = usb_if
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        Try
            Me.MyFlashDevice = Nothing
            EXPIO_SETUP_USB(MEM_PROTOCOL.EMMC)
            Utilities.Sleep(200)
            Dim EMMC_DETECT As FlashDetectResult = DetectFlash()
            If EMMC_DETECT.Successful Then
                Me.PRODUCT_REVISION = EMMC_DETECT.REVISION
                Dim chip_id_str As String = GetManufactureFromID(EMMC_DETECT.MFG) & " " & EMMC_DETECT.PRODUCT_NAME
                Dim connected_to_flash = FCUSB_IF.GetResourceString("ext_connected_emmc", "Connected to eMMC Flash ({0})")
                RaiseEvent PrintConsole(String.Format(connected_to_flash, chip_id_str))
                RaiseEvent PrintConsole("Product Revision: 0x" & EMMC_DETECT.REVISION.ToString("X").PadLeft(2, "0"c))
                EMMC_GotoState(EMMC_State.STANDBY)
                REG_CSD = EMMC_Get_CSD()
                EMMC_GotoState(EMMC_State.XFER)
                REG_XCSD = EMMC_Get_EXT_CSD()
                Me.MyBusWidth = EMMC_DetectBus() 'This returns 8 the first time, but future calls always returns 0
                If Not (Me.MyBusWidth > 0 AndAlso Me.MyBusWidth < 9) Then
                    RaiseEvent PrintConsole("Error: bus detection error!")
                    Return False
                End If
                Dim card_sector = LoadCardInformation()
                Dim device_matches() As Device = FCUSB_IF.MyDatabase.FindDevices(EMMC_DETECT, MemoryType.EMMC)
                'This section searches for the best match for devices that are in our library
                If device_matches IsNot Nothing AndAlso device_matches.Length = 1 Then
                    If (device_matches(0).SECTOR_COUNT = card_sector) Then
                        Me.MyFlashDevice = CType(device_matches(0), EMMCFLASH)
                    End If
                ElseIf device_matches IsNot Nothing AndAlso device_matches.Length > 0 Then
                    For Each device As EMMCFLASH In device_matches
                        If (device.SECTOR_COUNT = card_sector AndAlso device.Product_Revision = EMMC_DETECT.REVISION) Then
                            Me.MyFlashDevice = device
                            Exit For
                        End If
                    Next
                    If Me.MyFlashDevice Is Nothing Then
                        For Each device As EMMCFLASH In device_matches
                            If (device.SECTOR_COUNT = card_sector) Then
                                Me.MyFlashDevice = device
                                Exit For
                            End If
                        Next
                    End If
                End If
                If Me.MyFlashDevice IsNot Nothing Then
                    Dim flash_detected = FCUSB_IF.GetResourceString("flash_detected", "Flash detected: {0} ({1} bytes)")
                    RaiseEvent PrintConsole(String.Format(flash_detected, MyFlashDevice.NAME, Format(MyFlashDevice.FLASH_SIZE, "#,###")))
                    FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EMMC_SET_BUS, Nothing, Me.MyBusWidth) 'Sets our bus width (We will make this overrideable in the future)
                    MyFlashStatus = DeviceStatus.Supported
                Else
                    RaiseEvent PrintConsole("Flash device not found in eMMC library")
                    MyFlashStatus = DeviceStatus.NotSupported
                End If
                Return True
            Else
                MyFlashStatus = DeviceStatus.NotDetected
                Return False
            End If
        Catch ex As Exception
        End Try
        Return False
    End Function

    Private Function EMMC_GotoState(this_state As EMMC_State) As Boolean
        Dim usb_result As Boolean = False
        If this_state = EMMC_State.STANDBY Then
            usb_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EMMC_GOTO_STANDBY)
        ElseIf this_state = EMMC_State.XFER Then
            usb_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EMMC_GOTO_XFER)
        Else
            Return False
        End If
        If (Not usb_result) Then
            RaiseEvent PrintConsole("EMMC Error: unable to change states")
            Return False
        End If
        Utilities.Sleep(100)
        Return True
    End Function

    Private Function EMMC_Get_CSD() As Byte()
        Dim CSD_Register(15) As Byte 'Contains 16 bytes
        If FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EMMC_READ_CSD, CSD_Register) Then
            Return CSD_Register
        End If
        Return Nothing
    End Function

    Private Function EMMC_Get_EXT_CSD() As Byte()
        Dim ECSD(511) As Byte
        If FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EMMC_READ_EXT_CSD, Nothing, ECSD, 0) Then
            Return ECSD
        End If
        Return Nothing
    End Function

    Private Function EMMC_ReadStatus() As EMMC_STATUS
        Dim STATUS(0) As Byte
        If Not FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EMMC_STATUS, STATUS) Then Return EMMC_STATUS.Fatal_error
        Return CType(STATUS(0), EMMC_STATUS)
    End Function

    Private Function EMMC_DetectBus() As EMMC_BUS_WIDTH
        Dim BUS_RESULT(0) As Byte
        If Not FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EMMC_DETECT_BUS, BUS_RESULT) Then Return EMMC_BUS_WIDTH.FatalResult
        Return CType(BUS_RESULT(0), EMMC_BUS_WIDTH)
    End Function

    Private Function LoadCardInformation() As Integer
        RaiseEvent PrintConsole("EMMC Card Information")
        Dim sector_count = (CInt(REG_XCSD(215)) << 24) Or (CInt(REG_XCSD(214)) << 16) Or (CInt(REG_XCSD(213)) << 8) Or CInt(REG_XCSD(212))
        RaiseEvent PrintConsole("Flash sector count: " & sector_count.ToString("#,###"))
        Dim block_size As Integer = 512
        Select Case Me.MyBusWidth
            Case EMMC_BUS_WIDTH.FatalResult
            Case EMMC_BUS_WIDTH.NotDetected
            Case EMMC_BUS_WIDTH._1_BIT
                RaiseEvent PrintConsole(String.Format("Data bus detected (available DAT lines): {0}-bit", 1))
            Case EMMC_BUS_WIDTH._4_BIT
                RaiseEvent PrintConsole(String.Format("Data bus detected (available DAT lines): {0}-bit", 4))
            Case EMMC_BUS_WIDTH._8_BIT
                RaiseEvent PrintConsole(String.Format("Data bus detected (available DAT lines): {0}-bit", 8))
        End Select
        RaiseEvent PrintConsole("Supported data modes:")
        Dim device_type = REG_XCSD(196)
        If CBool(((device_type >> 7) And 1)) Then
            RaiseEvent PrintConsole("HS400: DDR at 200 MHz - 1.2V I/O")
        End If
        If CBool(((device_type >> 6) And 1)) Then
            RaiseEvent PrintConsole("HS400: DDR at 200 MHz - 1.8V I/O")
        End If
        If CBool(((device_type >> 5) And 1)) Then
            RaiseEvent PrintConsole("HS200: SDR at 200 MHz - 1.2V I/O")
        End If
        If CBool(((device_type >> 4) And 1)) Then
            RaiseEvent PrintConsole("HS200: SDR at 200 MHz - 1.8V I/O")
        End If
        If CBool(((device_type >> 5) And 1)) Then
            RaiseEvent PrintConsole("High-Speed: DDR at 52 MHz - 1.2V I/O")
        End If
        If CBool(((device_type >> 2) And 1)) Then
            RaiseEvent PrintConsole("High-Speed: DDR at 52 MHz - 1.8V or 3V I/O")
        End If
        If CBool(((device_type >> 1) And 1)) Then
            RaiseEvent PrintConsole("High-Speed: SDR at 52 MHz - 3V I/O")
        End If
        If CBool(((device_type >> 0) And 1)) Then
            RaiseEvent PrintConsole("High-Speed: SDR at 26 MHz - 3V I/O")
        End If
        Dim freq_unit As Integer = (REG_CSD(12) And &B111)
        Dim freq_mult As Integer = ((REG_CSD(12) And &B1111000) >> 3)
        Dim freq_float As Single = 0F
        Dim freq_base As Single = 0F
        Select Case freq_mult
            Case 1
                freq_float = 1.0F
            Case 2
                freq_float = 1.2F
            Case 3
                freq_float = 1.3F
            Case 4
                freq_float = 1.5F
            Case 5
                freq_float = 2.0F
            Case 6
                freq_float = 2.6F
            Case 7
                freq_float = 3.0F
            Case 8
                freq_float = 3.5F
            Case 9
                freq_float = 4.0F
            Case 10
                freq_float = 4.5F
            Case 11
                freq_float = 5.2F
            Case 12
                freq_float = 5.5F
            Case 13
                freq_float = 6.0F
            Case 14
                freq_float = 7.0F
            Case 15
                freq_float = 8.0F
        End Select
        Select Case freq_unit
            Case 1
                freq_base = 100000 '100KHz
            Case 2
                freq_base = 10000000'10MHz
            Case 3
                freq_base = 1000000000 '100MHz
        End Select
        RaiseEvent PrintConsole("Maximum transfer speed: " & ((freq_base * freq_float) / 1000000) & " MHz")
        Select Case (REG_CSD(10) And &HF)
            Case 8
                block_size = 256
                RaiseEvent PrintConsole("Block size: 256 bytes")
            Case 9
                block_size = 512
                RaiseEvent PrintConsole("Block size: 512 bytes")
        End Select
        Select Case REG_XCSD(192)
            Case 0
                RaiseEvent PrintConsole("eMMC version supported: 4.0")
            Case 1
                RaiseEvent PrintConsole("eMMC version supported: 4.1")
            Case 2
                RaiseEvent PrintConsole("eMMC version supported: 4.2")
            Case 3
                RaiseEvent PrintConsole("eMMC version supported: 4.3")
            Case 4
                RaiseEvent PrintConsole("eMMC version supported: 4.4")
            Case 5
                RaiseEvent PrintConsole("eMMC version supported: 4.41")
            Case 6
                RaiseEvent PrintConsole("eMMC version supported: 4.5")
            Case 7
                RaiseEvent PrintConsole("eMMC version supported: 5.0")
            Case 8
                RaiseEvent PrintConsole("eMMC version supported: 5.1")
            Case 9
                RaiseEvent PrintConsole("eMMC version supported: 5.2")
        End Select
        Dim EraseGroupSize As Int32 = 0
        If CBool(REG_XCSD(175) And 1) Then
            Dim HC_GROUP_SIZE = REG_XCSD(224) 'use high-capacity method
            EraseGroupSize = block_size * (HC_GROUP_SIZE * 1024)
        Else 'use old erase group size
            Dim ERASE_GRP_SIZE = ((REG_CSD(5) >> 2) And &H1F)
            Dim ERASE_GRP_MULT = (((REG_CSD(4) >> 5) And 7) + ((REG_CSD(5) And 3) << 3))
            EraseGroupSize = (ERASE_GRP_SIZE + 1) * (ERASE_GRP_MULT + 1) * block_size
        End If
        If Not EraseGroupSize = 0 Then Me.GROUP_SIZE = EraseGroupSize
        RaiseEvent PrintConsole("Block erase size is: " & Me.GROUP_SIZE.ToString("#,###") & " bytes")
        Me.ECSD_BOOT_SIZE_MULT = REG_XCSD(226)
        RaiseEvent PrintConsole("Boot partition size is: " & BOOT_SIZE.ToString("#,###") & " bytes")
        Return sector_count
    End Function

    Public Function GetFlashInfo() As (CSD As Byte(), XCSD As Byte())
        If REG_CSD Is Nothing OrElse REG_XCSD Is Nothing Then Return Nothing
        Return (REG_CSD, REG_XCSD)
    End Function


#Region "Public Interface"

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return Me.MyFlashDevice
        End Get
    End Property

    Public ReadOnly Property DeviceName As String Implements MemoryDeviceUSB.DeviceName
        Get
            Select Case MyFlashStatus
                Case DeviceStatus.Supported
                    Return MyFlashDevice.NAME
                Case DeviceStatus.NotSupported
                    Return Hex(MyFlashDevice.MFG_CODE).PadLeft(2, "0"c) & " " & Hex(MyFlashDevice.ID1).PadLeft(4, "0"c)
                Case Else
                    Dim no_flash_detected = FCUSB_IF.GetResourceString("no_flash_detected", "No Flash Detected")
                    Return no_flash_detected
            End Select
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            If Me.MemoryArea = FlashArea.Main Then
                Return MyFlashDevice.FLASH_SIZE
            ElseIf Me.MemoryArea = FlashArea.EMMC_BOOT0 Then
                Return Me.BOOT_SIZE
            ElseIf Me.MemoryArea = FlashArea.EMMC_BOOT1 Then
                Return Me.BOOT_SIZE
            Else
                Return 0
            End If
        End Get
    End Property

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Utilities.Sleep(10)
    End Sub

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    'Public Function ReadData(flash_address As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
    '    Try
    '        Dim EMMC_PACKET As UInt32 = 2
    '        Dim result As Boolean
    '        Dim data_out(data_count - 1) As Byte
    '        Dim setup_data() As Byte = SetupPacket_EMMC(flash_address, data_count, Me.MemoryArea)
    '        result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, data_out, EMMC_PACKET)
    '        If Not result Then Return Nothing 'Maybe print error?
    '        Return data_out
    '    Catch ex As Exception
    '    End Try
    '    Return Nothing
    'End Function

    Public Function ReadData(flash_address As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Try
            Dim Block_size As Integer = Me.MyFlashDevice.PAGE_SIZE
            Dim EMMC_PACKET As UInt32 = 2
            Dim data_out(data_count - 1) As Byte
            Dim ptr As Integer = 0
            Dim partial_block_count As Integer = CInt(flash_address Mod Block_size)
            If (data_count < Block_size) Then
                Dim setup_data() As Byte = SetupPacket_EMMC(flash_address, data_count, Me.MemoryArea)
                Dim result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, data_out, EMMC_PACKET)
                If Not result Then Return Nothing
                Return data_out
            ElseIf (Not partial_block_count = 0) Then
                Dim partial_block(partial_block_count - 1) As Byte
                Dim setup_data() As Byte = SetupPacket_EMMC(flash_address, partial_block_count, Me.MemoryArea)
                Dim result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, partial_block, EMMC_PACKET)
                If Not result Then Return Nothing
                Array.Copy(partial_block, 0, data_out, 0, partial_block_count)
                ptr += partial_block_count
                data_count -= partial_block_count
                flash_address += partial_block_count
            End If
            Dim blocks_to_read As Integer = CInt(Math.Ceiling(data_count / Block_size))
            Dim block_index As UInt32 = CUInt(flash_address \ Block_size)
            Dim block_data() = ReadBlocks(block_index, blocks_to_read)
            If block_data Is Nothing Then Return Nothing 'Error
            Array.Copy(block_data, 0, data_out, ptr, data_count)
            Return data_out
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Public Function WriteData(flash_address As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Try
            Dim EMMC_PACKET As UInt32 = 2
            Dim offset As UInt16 = CUShort(flash_address Mod MyFlashDevice.PAGE_SIZE)
            If (offset > 0) Then 'We have to read in the page, modify it and write it out with the rest
                Dim first_page() As Byte = ReadData(flash_address - offset, MyFlashDevice.PAGE_SIZE)
                Dim data_big(data_to_write.Length + offset - 1) As Byte
                Array.Copy(first_page, 0, data_big, 0, offset)
                Array.Copy(data_to_write, 0, data_big, offset, data_to_write.Length)
                data_to_write = data_big
                flash_address -= offset
            End If
            Dim bytes_needed As Integer = 0
            If (data_to_write.Length < MyFlashDevice.PAGE_SIZE) Then
                bytes_needed = (MyFlashDevice.PAGE_SIZE - data_to_write.Length)
            ElseIf (Not data_to_write.Length Mod MyFlashDevice.PAGE_SIZE = 0) Then
                bytes_needed = MyFlashDevice.PAGE_SIZE - (data_to_write.Length Mod MyFlashDevice.PAGE_SIZE)
            End If
            If (bytes_needed <> 0) Then 'We need to pad with data
                Dim last_page_addr = (flash_address + data_to_write.Length + bytes_needed) - MyFlashDevice.PAGE_SIZE
                Dim last_page() As Byte = ReadData(last_page_addr, MyFlashDevice.PAGE_SIZE)
                Dim data_end As Integer = data_to_write.Length
                ReDim Preserve data_to_write(data_end + bytes_needed - 1)
                Array.Copy(last_page, MyFlashDevice.PAGE_SIZE - bytes_needed, data_to_write, data_end, bytes_needed)
            End If
            Dim data_count As Integer = data_to_write.Length
            Dim setup() As Byte = SetupPacket_EMMC(flash_address, data_count, Me.MemoryArea)
            Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.EXPIO_WRITEDATA, setup, data_to_write, EMMC_PACKET)
            If result Then FCUSB_USB.USB_WaitForComplete() 'Checks for WAIT flag to clear
            Return result
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        Dim total_blocks As Integer = CInt(MyFlashDevice.FLASH_SIZE / GROUP_SIZE) '60704 
        RaiseEvent SetProgress(0)
        For sector_index = 0 To total_blocks - 1
            Dim erase_result = SectorErase(sector_index)
            If (sector_index Mod 50 = 0) Then
                Dim percent As Integer = CInt(Math.Floor((sector_index / (total_blocks - 1)) * 100))
                RaiseEvent SetProgress(percent)
            End If
        Next
        RaiseEvent SetProgress(0)
        Return True 'No error
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Return (CLng(sector_index) * CLng(MyFlashDevice.SECTOR_SIZE))
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Dim base_addr = SectorFind(sector_index)
        Dim page_addr = (base_addr \ MyFlashDevice.PAGE_SIZE)
        Dim erase_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_SECTORERASE, Nothing, CUInt(page_addr))
        Utilities.Sleep(50)
        Return erase_result
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Dim flash_address As Long = SectorFind(sector_index)
        Return WriteData(flash_address, data)
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return MyFlashDevice.SECTOR_SIZE 'Mb004
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return MyFlashDevice.SECTOR_COUNT
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return MyFlashDevice.PAGE_SIZE
    End Function

    Public Function EMMC_Write_ExtCSD(register As Integer, value As Byte) As Boolean
        Dim usb_value As UInt32 = (CUInt(value) << 16UI) Or CUInt(register And 255)
        Return FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EMMC_WR_EXT_CSD, Nothing, usb_value)
    End Function

    Public Function GetDensitySize() As String
        If MyFlashDevice Is Nothing Then Return "Nothing"
        Dim sector_count = MyFlashDevice.SECTOR_COUNT
        Const TOLERANCE As Integer = 1500000 '750MB+-
        Dim table As New Dictionary(Of Integer, String) From {
            {3817472, "2GB"},
            {7503872, "4GB"},
            {15269888, "8GB"},
            {30777344, "16GB"},
            {61071360, "32GB"},
            {122142720, "64GB"},
            {244285440, "128GB"},
            {488570880, "256GB"}
        }
        For Each kvp In table
            If Math.Abs(sector_count - kvp.Key) <= TOLERANCE Then
                Return kvp.Value
            End If
        Next
        Return "Unknown"
    End Function

#End Region

    Private Function ReadBlocks(block_index As UInt32, block_count As Integer) As Byte()
        Try
            Dim result As Boolean
            Dim blk_size As Integer = 512
            Dim data_size As Integer = (block_count * blk_size)
            Dim data_out(data_size - 1) As Byte
            Dim flash_address As Long = (block_index * blk_size)
            Dim setup_data() As Byte = SetupPacket_EMMC(flash_address, data_size, Me.MemoryArea)
            result = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EMMC_RD_BLOCKS, setup_data, data_out, 0)
            If Not result Then Return Nothing 'Maybe print error?
            Return data_out
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Function SetupPacket_EMMC(flash_addr As Long, transfer_size As Integer, memory_area As FlashArea) As Byte()
        Dim setup_data(12) As Byte '13 bytes total
        setup_data(0) = CByte(flash_addr And 255)
        setup_data(1) = CByte((flash_addr >> 8) And 255)
        setup_data(2) = CByte((flash_addr >> 16) And 255)
        setup_data(3) = CByte((flash_addr >> 24) And 255)
        setup_data(4) = CByte((flash_addr >> 32) And 255)
        setup_data(5) = CByte((flash_addr >> 40) And 255)
        setup_data(6) = CByte((flash_addr >> 48) And 255)
        setup_data(7) = CByte((flash_addr >> 56) And 255)
        setup_data(8) = CByte(transfer_size And 255)
        setup_data(9) = CByte((transfer_size >> 8) And 255)
        setup_data(10) = CByte((transfer_size >> 16) And 255)
        setup_data(11) = CByte((transfer_size >> 24) And 255)
        setup_data(12) = CByte(memory_area And 255) '0, 3 or 4 (MAIN/BOOT0/BOOT1)
        Return setup_data
    End Function

    Private Function DetectFlash() As FlashDetectResult
        Dim result As New FlashDetectResult
        result.Successful = False
        Try
            Dim ident_data(15) As Byte 'Contains 16 bytes
            Dim prod_chars(5) As Byte 'This reads the CID Register from the device
            If Not FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_RDID, ident_data) Then Return result
            result.MFG = ident_data(15)
            If result.MFG = 0 Or result.MFG = 255 Then Return result
            prod_chars(0) = ident_data(12) '[CID Bits 103..96]
            prod_chars(1) = ident_data(11) '[CID Bits 95..88]
            prod_chars(2) = ident_data(10) '[CID Bits 87..80]
            prod_chars(3) = ident_data(9) '[CID Bits 79..72]
            prod_chars(4) = ident_data(8) '[CID Bits 71..64]
            prod_chars(5) = ident_data(7) '[CID Bits 63..56]
            result.REVISION = ident_data(6) '[CID Bits 55..48]
            result.PRODUCT_NAME = Utilities.Bytes.ToChrString(prod_chars)
            If String.IsNullOrEmpty(result.PRODUCT_NAME) Then Return result
            result.Successful = True
        Catch ex As Exception
        End Try
        Return result
    End Function

    Private Function GetManufactureFromID(mfg As Byte) As String
        Select Case mfg
            Case 1
                Return "SkyHigh"
            Case &H11
                Return "Kioxia" 'Formely Toshiba
            Case &H13, &HFE
                Return "Micron"
            Case &H15
                Return "Samsung"
            Case &H45
                Return "SanDisk"
            Case &H52
                Return "Alliance"
            Case &H70
                Return "Kingston"
            Case &H88
                Return "FORESEE"
            Case &H90
                Return "SK Hynix"
            Case &H9D
                Return "ISSI"
            Case &HF6
                Return "SMARTsemi"
            Case &HFB
                Return "Swissbit"
            Case Else
                Return "Unknown (0x" & mfg.ToString("X") & ")"
        End Select
    End Function

    Private Function EXPIO_SETUP_USB(mode As MEM_PROTOCOL) As Boolean
        Try
            Dim result_data(0) As Byte
            Dim result As Boolean = FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_INIT, result_data, CUInt(mode Or (10 << 16)))
            Return result
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return Me.MyFlashDevice.ERASE_REQUIRED
    End Function

    Private Enum EMMC_BUS_WIDTH As Byte
        FatalResult = 255
        NotDetected = 0
        _1_BIT = 1
        _4_BIT = 4
        _8_BIT = 8
    End Enum

    Private Enum EMMC_STATUS As Byte
        No_error = 0
        Wait_Timeout = 1
        Crc_Error = 2
        Operation_OK = 3
        Operation_Fail = 4
        Fatal_error = 255
    End Enum

    Private Enum EMMC_State
        STANDBY
        XFER
    End Enum


End Class

