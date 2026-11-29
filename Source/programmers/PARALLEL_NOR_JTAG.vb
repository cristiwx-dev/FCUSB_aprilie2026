Imports FlashcatUSB.CFI
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class PARALLEL_NOR_JTAG : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Public JTAG_CFI_IF As JTAG_CFI = Nothing
    Public BASE_ADDR As UInt32 = 0 'Address where this CFI flash is located

    Sub New(parent_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = parent_if
        Me.FCUSB_USB = usb_if
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(usb_if)
        Me.JTAG_CFI_IF = New JTAG_CFI(MyJTAG)
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        Return JTAG_CFI_IF.CFI_Detect(Me.BASE_ADDR)
    End Function

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return Nothing
        End Get
    End Property

    Public ReadOnly Property DeviceName As String Implements MemoryDeviceUSB.DeviceName
        Get
            Return JTAG_CFI_IF.CFI_GetFlashName()
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Return JTAG_CFI_IF.CFI_GetFlashSize()
        End Get
    End Property

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Me.JTAG_CFI_IF.CFI_WaitUntilReady()
    End Sub

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return Me.JTAG_CFI_IF.CFI_GetSectorSize(sector)
    End Function

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Return Me.JTAG_CFI_IF.CFI_ReadFlash(CUInt(flash_offset), data_count)
    End Function

    Public Function WriteData(flash_offset As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Return JTAG_CFI_IF.CFI_WriteData(CUInt(flash_offset), data_to_write)
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        JTAG_CFI_IF.CFI_EraseDevice()
        Return True
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Return JTAG_CFI_IF.CFI_FindSectorBase(sector_index)
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Return JTAG_CFI_IF.CFI_Sector_Erase(sector_index)
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return JTAG_CFI_IF.CFI_SectorCount
    End Function

    Public Function SectorWrite(sector_index As Integer, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Return JTAG_CFI_IF.CFI_SectorWrite(sector_index, data_to_write)
    End Function

    Public Function ResetDevice(addr As Long) As Boolean
        Me.JTAG_CFI_IF.CFI_ReadMode()
        Return True
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return EraseRequirement.BySector
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return 0
    End Function


End Class
