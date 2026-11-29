Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class I2C_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Public I2C_DEVICE_LIST As List(Of I2C_DEVICE)
    Private MyFlashDevice As I2C_DEVICE = Nothing
    Private DeviceDetected As Boolean = False

    Public Property SPEED As I2C_SPEED_MODE = I2C_SPEED_MODE._400kHz
    Public Property ADDRESS As Byte = &HA0

    Sub New(fc_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = fc_if
        Me.FCUSB_USB = usb_if
        I2C_DEVICE_LIST = New List(Of I2C_DEVICE)
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX01", &HA0, 128, 1, 8))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX02", &HA0, 256, 1, 8))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX03", &HA0, 256, 1, 16))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX04", &HA0, 512, 1, 16))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX05", &HA0, 512, 1, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX08", &HA0, 1024, 1, 16))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX16", &HA0, 2048, 1, 16))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX32", &HA0, 4096, 2, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX64", &HA0, 8192, 2, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX128", &HA0, 16384, 2, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX256", &HA0, 32768, 2, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XX512", &HA0, 65536, 2, 32))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XXM01", &HA0, 131072, 2, 128))
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("24XXM02", &HA0, 262144, 2, 256) With {.Delay = 10})
        I2C_DEVICE_LIST.Add(New I2C_DEVICE("Skyworks Si514", &H55, 0, 1, 1) With {.DeviceType = I2CDeviceType.Skyworks})
    End Sub

    Public Sub SelectDeviceIndex(ic2_eeprom_index As Integer)
        If (ic2_eeprom_index = -1) Then
            Me.MyFlashDevice = Nothing
        Else
            Me.MyFlashDevice = I2C_DEVICE_LIST.Item(ic2_eeprom_index)
        End If
        If Me.MyFlashDevice IsNot Nothing Then
            Me.ADDRESS = Me.MyFlashDevice.HardwareAddress
        End If
    End Sub

    Public Sub SelectDeviceIndex(ic2_eeprom_name As String)
        Me.MyFlashDevice = Nothing
        For Each i2c_device In I2C_DEVICE_LIST
            If i2c_device.NAME.ToUpper.Equals(ic2_eeprom_name.ToUpper) Then
                Me.MyFlashDevice = i2c_device
                Exit For
            End If
        Next
        If Me.MyFlashDevice IsNot Nothing Then
            Me.ADDRESS = Me.MyFlashDevice.HardwareAddress
        End If
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        Me.DeviceDetected = False
        If MyFlashDevice Is Nothing Then Return False
        Dim setup_data(6) As Byte
        setup_data(0) = Me.ADDRESS
        setup_data(1) = MyFlashDevice.AddressSize
        setup_data(2) = CByte(Me.SPEED)
        setup_data(3) = CByte(MyFlashDevice.Delay And 255)
        setup_data(4) = CByte((MyFlashDevice.PAGE_SIZE >> 8) And 255)
        setup_data(5) = CByte(MyFlashDevice.PAGE_SIZE And 255)
        If MyFlashDevice.DeviceType = I2CDeviceType.EEPROM Then
            setup_data(6) = 0 'EEPROM device
        ElseIf MyFlashDevice.DeviceType = I2CDeviceType.Skyworks Then
            setup_data(6) = 1 'Skyworks XO
        End If
        If Not FCUSB_USB.USB_CONTROL_MSG_OUT(USB.USBREQ.I2C_INIT, setup_data) Then Return False
        Utilities.Sleep(50) 'Wait for IO VCC to charge up
        If MyFlashDevice.DeviceType = I2CDeviceType.EEPROM Then
            Me.DeviceDetected = (GetResultStatus() = I2C_STATUS.CONNECTED)
        ElseIf MyFlashDevice.DeviceType = I2CDeviceType.Skyworks Then
            Me.DeviceDetected = True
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
            If MyFlashDevice Is Nothing Then Return String.Empty
            Return MyFlashDevice.NAME
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            If MyFlashDevice Is Nothing Then Return 0
            Return MyFlashDevice.FLASH_SIZE
        End Get
    End Property

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return CInt(Me.DeviceSize)
    End Function

    Public Function IsConnected() As Boolean
        Try
            Return DeviceDetected
        Catch ex As Exception
        End Try
        Return False
    End Function

    Private Function GetResultStatus() As I2C_STATUS
        Try
            Dim packet_out(0) As Byte
            If Not FCUSB_USB.USB_CONTROL_MSG_IN(USB.USBREQ.I2C_RESULT, packet_out) Then Return I2C_STATUS.USBFAIL
            Return CType(packet_out(0), I2C_STATUS)
        Catch ex As Exception
            Return I2C_STATUS.ERROR
        End Try
    End Function

    Private Enum I2C_STATUS As Byte
        USBFAIL = 0
        NOERROR = &H50
        [ERROR] = &H51
        CONNECTED = &H52
        NOTDETECTED = &H53
    End Enum

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        Try
            Dim setup_data(6) As Byte
            Dim result As Boolean = False
            setup_data(0) = CByte((flash_offset >> 24) And 255)
            setup_data(1) = CByte((flash_offset >> 16) And 255)
            setup_data(2) = CByte((flash_offset >> 8) And 255)
            setup_data(3) = CByte(flash_offset And 255)
            setup_data(4) = CByte((data_count >> 16) And 255)
            setup_data(5) = CByte((data_count >> 8) And 255)
            setup_data(6) = CByte(data_count And 255)
            Dim data_out(data_count - 1) As Byte
            result = FCUSB_USB.USB_SETUP_BULKIN(USB.USBREQ.I2C_READEEPROM, setup_data, data_out, CUInt(data_count))
            If Not result Then Return Nothing
            If GetResultStatus() = I2C_STATUS.NOERROR Then Return data_out
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Public Function WriteData(flash_offset As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Try
            Dim setup_data(6) As Byte
            Dim data_count As Integer = data_to_write.Length
            Dim result As Boolean = False
            setup_data(0) = CByte((flash_offset >> 24) And 255)
            setup_data(1) = CByte((flash_offset >> 16) And 255)
            setup_data(2) = CByte((flash_offset >> 8) And 255)
            setup_data(3) = CByte(flash_offset And 255)
            setup_data(4) = CByte((data_count >> 16) And 255)
            setup_data(5) = CByte((data_count >> 8) And 255)
            setup_data(6) = CByte(data_count And 255)
            result = FCUSB_USB.USB_SETUP_BULKOUT(USB.USBREQ.I2C_WRITEEEPROM, setup_data, data_to_write, CUInt(data_count))
            If Not result Then Return False
            FCUSB_USB.USB_WaitForComplete() 'It may take a few microseconds to complete
            Dim WriteStatus As I2C_STATUS = GetResultStatus()
            If WriteStatus = I2C_STATUS.NOERROR Then Return True
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function ReadRegister(reg As Byte, ByRef return_value As Byte) As Boolean
        Dim buffer(0) As Byte
        Dim index_out As UInt32 = CUInt(reg)
        Dim result = FCUSB_USB.USB_CONTROL_MSG_IN(USB.USBREQ.I2C_REG_RD, buffer, index_out)
        If result Then return_value = buffer(0)
        Return result
    End Function

    Public Function WriteRegister(reg As Byte, value As Byte) As Boolean
        Dim index_out As UInt32 = CUInt((CInt(value) << 8) Or reg)
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USB.USBREQ.I2C_REG_WR, Nothing, index_out)
        Utilities.Sleep(5)
        Return result
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        Dim black_data(CInt(Me.DeviceSize - 1)) As Byte
        Utilities.FillByteArray(black_data, 255)
        Return WriteData(0, black_data)
    End Function

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Utilities.Sleep(100)
    End Sub

    Public Function SectorFind(SectorIndex As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Return 0
    End Function

    Public Function SectorErase(SectorIndex As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Return True
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return 1
    End Function

    Public Function SectorWrite(SectorIndex As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Return False 'Not supported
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


#Region "Skyworks Si514"
    Private Const FXO As UInteger = 31980000UI
    Private Const FVCO_MIN As UInteger = 2080000000UI
    Private Const FVCO_MAX As UInteger = 2500000000UI
    Private Const HS_DIV_MAX As UShort = 1022
    Private Const SI514_MIN_FREQ As UInteger = 100000UI
    Private Const SI514_MAX_FREQ As UInteger = 250000000UI

    Public Function Skyworks_Si514() As Boolean
        If Not SI514_TurnOff() Then
            FCUSB_IF.PrintConsole("Skyworks Si514: failed to command to disable output")
            Return False
        End If
        'SI514_SetFrequency(3141592UI)
        'SI514_SetFrequency(50000000UI)
        'SI514_SetFrequency(54240000UI)
        'SI514_SetFrequency(SI514_MIN_FREQ)
        'SI514_TurnOn()
        FCUSB_IF.PrintConsole("Skyworks Si514 ready for operation")
        Return True
    End Function

    Public Function SI514_TurnOff() As Boolean
        Return WriteRegister(132, 0)
    End Function

    Public Function SI514_TurnOn() As Boolean
        Return WriteRegister(132, &B101) 'Enable output
    End Function

    Public Function SI514_SetFrequency(freq_value As UInt32) As Boolean
        Dim ls_freq As ULong = CULng(freq_value)
        Dim ls_div_bits As Byte
        Dim m_frac As UInt32
        Dim m_int As Byte
        If (freq_value < SI514_MIN_FREQ) OrElse (freq_value > SI514_MAX_FREQ) Then Return False
        If freq_value >= (FVCO_MIN / HS_DIV_MAX) Then
            ls_div_bits = 0
        Else
            Dim res As Byte = 1
            Dim tmp As UInteger = 2 * HS_DIV_MAX
            While tmp <= (HS_DIV_MAX * 32)
                If (freq_value * tmp) >= FVCO_MIN Then Exit While
                res += CByte(1)
                tmp <<= 1
            End While
            ls_div_bits = res
            ls_freq = freq_value << res
        End If

        Dim hs_div As UInt16 = CUShort(CInt(((((FVCO_MIN >> 1) \ ls_freq) + 1UL) << 1)) And &HFFFF)
        Dim m As ULong = CULng(((ls_freq * hs_div) << 29) + CLng(FXO / 2))
        m = (m \ FXO)
        m_frac = CUInt(m And &HFFFFFFFFUL) And (CUInt(1 << 29) - 1UI)
        m_int = CByte(CInt((m >> 29)) And 255)

        Dim lp As Byte = &H44
        If m_int < 65 OrElse (m_int = 65 AndAlso m_frac <= 139575831) Then
            lp = &H22
        ElseIf m_int < 67 OrElse (m_int = 67 AndAlso m_frac <= 461581994) Then
            lp = &H23
        ElseIf m_int < 72 OrElse (m_int = 72 AndAlso m_frac <= 503383578) Then
            lp = &H33
        ElseIf m_int < 75 OrElse (m_int = 75 AndAlso m_frac <= 452724474) Then
            lp = &H34
        End If

        WriteRegister(0, lp) 'Write registers 0,5-11
        WriteRegister(5, CByte(m_frac And 255))
        WriteRegister(6, CByte((m_frac >> 8) And 255))
        WriteRegister(7, CByte((m_frac >> 16) And 255))
        WriteRegister(8, CByte(((m_frac >> 24) Or (m_int << 5)) And 255))
        WriteRegister(9, CByte(m_int >> 3))
        WriteRegister(10, CByte(hs_div And 255))
        WriteRegister(11, CByte(((hs_div >> 8) Or (ls_div_bits << 4)) And 255))
        WriteRegister(132, 1) 'Calibrate the VCO
        Return True
    End Function


#End Region


End Class
