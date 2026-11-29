Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.JTAG_SPI
Imports FlashcatUSB.USB

Public Class SPI_NOR_JTAG : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Public JTAG_SPI_IF As JTAG_SPI = Nothing

    Public SPI_MEM_TYPE As JTAG_SPI_Type = JTAG_SPI_Type.BCM_MIPS

    Sub New(parent_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = parent_if
        Me.FCUSB_USB = usb_if
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(usb_if)
        Me.JTAG_SPI_IF = New JTAG_SPI(MyJTAG)
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        Return Me.JTAG_SPI_IF.SPI_Detect(Me.SPI_MEM_TYPE)
    End Function

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return JTAG_SPI_IF.SPI_Part
        End Get
    End Property

    Public ReadOnly Property DeviceName As String Implements MemoryDeviceUSB.DeviceName
        Get
            Return JTAG_SPI_IF.SPI_Part.NAME
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Return JTAG_SPI_IF.SPI_Part.FLASH_SIZE
        End Get
    End Property

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        JTAG_SPI_IF.SPI_WaitUntilReady()
    End Sub

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return JTAG_SPI_IF.SPI_GetSectorSize(sector)
    End Function

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Return JTAG_SPI_IF.SPI_ReadFlash(CUInt(flash_offset), data_count)
    End Function

    Public Function WriteData(flash_offset As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Return JTAG_SPI_IF.SPI_WriteData(CUInt(flash_offset), data_to_write)
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        Return JTAG_SPI_IF.SPI_EraseBulk()
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Return JTAG_SPI_IF.SPI_FindSectorBase(sector_index)
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Return JTAG_SPI_IF.SPI_SectorErase(sector_index)
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return JTAG_SPI_IF.SPI_SectorCount()
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Return JTAG_SPI_IF.SPI_SectorWrite(sector_index, data)
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return JTAG_SPI_IF.SPI_Part.ERASE_REQUIRED
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return JTAG_SPI_IF.SPI_Part.PAGE_SIZE
    End Function


End Class
