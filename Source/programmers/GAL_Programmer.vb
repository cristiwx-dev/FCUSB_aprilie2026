'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class GAL_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Private MySelectedGalDevice As GAL_Device
    Private MyGalDevices As New List(Of GAL_Device)

    Sub New(fc_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = fc_if
        Me.FCUSB_USB = usb_if
        MyGalDevices.Add(New GAL_Device With {.Name = "ATF750C", .Fuses = 14499, .Pins = 24, .Rows = 84, .Bits = 171})
        Me.MySelectedGalDevice = New GAL_Device With {.Name = "Not Selected"}
    End Sub

    Public Function SelectDevice(device_name As String) As Boolean
        For Each device In Me.MyGalDevices
            If device.Name.Equals(device_name) Then
                Me.MySelectedGalDevice = device
                Return True
            End If
        Next
        Return False
    End Function

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        Return FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_INIT)
    End Function

#Region "Public methods"

    Public ReadOnly Property GetDevice As Device Implements MemoryDeviceUSB.GetDevice
        Get
            Return Nothing
        End Get
    End Property

    Public ReadOnly Property DeviceName As String Implements MemoryDeviceUSB.DeviceName
        Get
            Return Me.MySelectedGalDevice.Name
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Return CLng(Math.Ceiling(Me.MySelectedGalDevice.Fuses / 8))
        End Get
    End Property

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Threading.Thread.Sleep(100)
    End Sub

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return 0
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Return 0
    End Function

    Public Function SectorErase(sector_index As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Return False
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return 0
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Return False
    End Function

    Public Function PageSize() As UShort Implements MemoryDeviceUSB.PageSize
        Return 0
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return EraseRequirement.EntireDevice
    End Function

#End Region

    Public Function ReadPES() As Byte()
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_11V) 'VH
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(250)
        FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_READ_PES)
        If Not USB_Res Then Return Nothing 'ERROR
        Dim ID_DATA(9) As Byte
        USB_Res = Me.FCUSB_USB.USB_SETUP_BULKIN(USBREQ.SRAM_READ, Nothing, ID_DATA, CUInt(ID_DATA.Length))
        If Not USB_Res Then Return Nothing 'ERROR
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return ID_DATA
    End Function

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Dim bitstream(CInt(MySelectedGalDevice.Fuses / 8)) As Byte
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_11V) 'VH
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(250)
        USB_Res = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_READ_FUSES)
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(500) 'Lets wait for the data to be read into the SRAM buffer
        USB_Res = Me.FCUSB_USB.USB_SETUP_BULKIN(USBREQ.SRAM_READ, Nothing, bitstream, CUInt(bitstream.Length))
        If Not USB_Res Then Return Nothing 'ERROR
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return bitstream
    End Function

    Public Function WriteData(flash_offset As Long, fuse_data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Dim bitstream(CInt(MySelectedGalDevice.Fuses / 8)) As Byte
        Array.Copy(fuse_data, 0, bitstream, 0, bitstream.Length)
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_11V) 'VH
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(250)
        USB_Res = Me.FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.SRAM_WRITE, Nothing, fuse_data, CUInt(fuse_data.Length))
        If Not USB_Res Then Return Nothing 'ERROR
        USB_Res = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_WRITE_FUSES)
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(2000) 'Lets wait for the data to be write the SRAM buffer
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return True
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V5) 'VHB
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(250)
        FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_ERASE)
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(250)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return True
    End Function

    Public Function ReadRow(row As Integer) As Byte()
        Dim bitstream(CInt(MySelectedGalDevice.Bits) - 1) As Byte
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_11V) 'VH
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(100)
        USB_Res = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CUInt((row << 8) Or CPLD_CTR_MSG.ATF750C_READ_ROW))
        Utilities.Sleep(50)
        USB_Res = Me.FCUSB_USB.USB_SETUP_BULKIN(USBREQ.SRAM_READ, Nothing, bitstream, CUInt(bitstream.Length))
        If Not USB_Res Then Return Nothing 'ERROR
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return bitstream
    End Function

    Public Function SecureDevice() As Boolean
        Dim USB_Res As Boolean
        If (FCUSB_USB.HW_VERSION = 2.4F) Then
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_11V) 'VH
        Else
            USB_Res = EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        End If
        If Not USB_Res Then Return Nothing 'ERROR
        Utilities.Sleep(100)
        USB_Res = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.ATF750C, Nothing, CPLD_CTR_MSG.ATF750C_SECURE)
        Utilities.Sleep(50)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        Return USB_Res
    End Function

    Private Function EXPIO_VPP_SET(vpp_level As FCUSB_VPP_SET) As Boolean
        Dim pin_index As UInt32 = FCUSB_HW_IOCTRL.VPP_SET
        Dim io_cfg As UInt32 = FCUSB_HW_IOCONFIG.None
        Dim opt As UInt32 = vpp_level
        Dim usb_cmd As UInt32 = (CUInt(opt) << 12) Or (CUInt(io_cfg) << 8) Or pin_index
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CTRL, Nothing, usb_cmd)
        Utilities.Sleep(10)
        Return result
    End Function

    Private Structure GAL_Device
        Dim Name As String
        Dim Fuses As Integer
        Dim Pins As Integer
        Dim Rows As Integer
        Dim Bits As Integer
    End Structure

    Private Enum CPLD_CTR_MSG As UInt32
        ATF750C_INIT = 1
        ATF750C_READ_PES = 2
        ATF750C_ERASE = 3
        ATF750C_READ_FUSES = 5
        ATF750C_WRITE_FUSES = 6
        ATF750C_SECURE = 7
        ATF750C_READ_ROW = 8
        ATF750C_DEBUG = 9
    End Enum


End Class
