'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class RAW_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Property MyFlashDevice As P_RAW
    Public Property MyTechnology As E_RAW_TYPE = E_RAW_TYPE.NONE

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Private RawBlockSize As Integer = 128 '128 'Number of pages per block = 64KB write blocks

    Sub New(parent_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = parent_if
        Me.FCUSB_USB = usb_if
    End Sub

    Public Sub SelectDevice(selected_prog As P_RAW, technology As E_RAW_TYPE)
        Me.MyFlashDevice = selected_prog
        Me.MyTechnology = technology
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        If Me.MyFlashDevice Is Nothing Then Return False
        Dim mode As E_PARALLEL_WRITEDATA
        If MyFlashDevice.NAME.StartsWith("CY7C1079DV33") Then
            mode = E_PARALLEL_WRITEDATA.Raw_X8SP
        Else
            mode = E_PARALLEL_WRITEDATA.Raw
        End If
        Dim mem_port As MEM_PROTOCOL
        If (mode = E_PARALLEL_WRITEDATA.Raw_X8SP) Then
            mem_port = MEM_PROTOCOL.SRAM_X8_SP
        ElseIf (Me.MyFlashDevice.MemoryBus = E_BUS_WIDTH.X16) Then
            mem_port = MEM_PROTOCOL.NOR_X16_WORD
        ElseIf (Me.MyFlashDevice.MemoryBus = E_BUS_WIDTH.X8) Then
            mem_port = MEM_PROTOCOL.NOR_X8
        Else
            Return False
        End If
        Dim result_data(0) As Byte
        If Not FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_INIT, result_data, CUInt(mem_port)) Then
            Return False
        End If
        If Not (result_data(0) = &H17) Then Return False
        If (Me.MyTechnology = E_RAW_TYPE.RAM) Then
            FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_MODE_WRITE, Nothing, mode)
        End If
        Return True
    End Function

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return Me.MyFlashDevice
        End Get
    End Property

    Public ReadOnly Property DeviceName As String Implements MemoryDeviceUSB.DeviceName
        Get
            If MyTechnology = E_RAW_TYPE.RAM Then
                Return "RAM " & Me.MyFlashDevice.NAME
            ElseIf MyTechnology = E_RAW_TYPE.ROM Then
                Return "ROM " & Me.MyFlashDevice.NAME
            End If
            Return Me.MyFlashDevice.NAME
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Return Me.MyFlashDevice.FLASH_SIZE
        End Get
    End Property

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Utilities.Sleep(10)
    End Sub

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return FCUSB_USB
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return (PageSize() * RawBlockSize)
    End Function

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Dim data_out(data_count - 1) As Byte
        Dim setup_data() As Byte = GetSetupPacket_NOR(CUInt(flash_offset), data_count, PageSize)
        Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, data_out, 0)
        If Not result Then Return Nothing
        Return data_out
    End Function

    Public Function WriteData(flash_offset As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Try
            Dim setup_data() As Byte = GetSetupPacket_NOR(CUInt(flash_offset), data_to_write.Length, PageSize)
            Dim success = FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.EXPIO_WRITEDATA, setup_data, data_to_write, 0)
            Dim wait_success = FCUSB_USB.USB_WaitForComplete()
            Return success
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        Throw New NotImplementedException()
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Dim base_addr As Long = (sector_index * SectorSize(0))
        Return base_addr
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Return True 'No need to erase sector on SRAM or FeRAM
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Dim secotr_cnt As Integer = CInt(MyFlashDevice.FLASH_SIZE / SectorSize(0))
        Return secotr_cnt
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Dim ram_addr As Long = SectorFind(sector_index)
        Return WriteData(ram_addr, data)
    End Function
    'Sets access and write pulse timings for MACH1 using NOR PARALLEL mode
    Public Sub EXPIO_SETTIMING(read_access As Integer, we_pulse As Integer)
        FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_TIMING, Nothing, CUInt(read_access << 8 Or we_pulse))
    End Sub

    Private Function GetSetupPacket_NOR(Address As UInt32, Count As Integer, PageSize As UInt16) As Byte()
        Dim data_in(19) As Byte '18 bytes total
        data_in(0) = CByte(Address And 255)
        data_in(1) = CByte((Address >> 8) And 255)
        data_in(2) = CByte((Address >> 16) And 255)
        data_in(3) = CByte((Address >> 24) And 255)
        data_in(4) = CByte(Count And 255)
        data_in(5) = CByte((Count >> 8) And 255)
        data_in(6) = CByte((Count >> 16) And 255)
        data_in(7) = CByte((Count >> 24) And 255)
        data_in(8) = CByte(PageSize And 255) 'This is how many bytes to increment between operations
        data_in(9) = CByte((PageSize >> 8) And 255)
        Return data_in
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return Me.MyFlashDevice.ERASE_REQUIRED
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return MyFlashDevice.PAGE_SIZE
    End Function

End Class
