'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.USB

Public Class EPROM_Programmer : Implements MemoryDeviceUSB
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE = Nothing

    Public Property MyFlashDevice As OTP_EPROM
    Public Property MyFlashStatus As DeviceStatus = DeviceStatus.NotDetected
    Public Property MyAdapter As MEM_PROTOCOL 'This is the kind of socket adapter connected and the mode it is in

    Public Event PrintConsole(message As String) Implements MemoryDeviceUSB.PrintConsole
    Public Event SetProgress(percent As Integer) Implements MemoryDeviceUSB.SetProgress

    Private EEPROM_TYPE As EPROM_UNIQUE

    Sub New(fc_if As FlashcatInterface, usb_if As FCUSB_DEVICE)
        Me.FCUSB_IF = fc_if
        Me.FCUSB_USB = usb_if
    End Sub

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
                    Return Hex(MyFlashDevice.MFG_CODE).PadLeft(2, CChar("0")) & " " & Hex(MyFlashDevice.ID1).PadLeft(4, CChar("0"))
                Case Else
                    Dim no_flash_detected = FCUSB_IF.GetResourceString("no_flash_detected", "No Flash Detected")
                    Return no_flash_detected
            End Select
        End Get
    End Property

    Public ReadOnly Property DeviceSize As Long Implements MemoryDeviceUSB.DeviceSize
        Get
            Dim NOR_FLASH As OTP_EPROM = DirectCast(MyFlashDevice, OTP_EPROM)
            Return NOR_FLASH.FLASH_SIZE
        End Get
    End Property

    Public Function SectorSize(sector As Integer) As Integer Implements MemoryDeviceUSB.SectorSize
        Return 8192 'Program 8KB at a time
    End Function

    Public Sub WaitUntilReady() Implements MemoryDeviceUSB.WaitUntilReady
        Utilities.Sleep(100)
    End Sub

    Public Function DeviceInit() As Boolean Implements MemoryDeviceUSB.DeviceInit
        MyFlashDevice = Nothing
        If EPROM_Detect() Then
            Dim wr_mode_supported = FCUSB_IF.GetResourceString("ext_write_mode_supported", "Write mode supported")
            If (MyFlashDevice.IFACE = VCC_IF.X16_5V_VPP) Then
                EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_X16)
                Me.MyAdapter = MEM_PROTOCOL.EPROM_X16
                FCUSB_IF.PrintConsole(wr_mode_supported & ": EPROM (16-bit)")
            ElseIf MyFlashDevice.IFACE = VCC_IF.X8_5V_VPP Then
                If (MyFlashDevice.MFG_CODE = &H1E AndAlso MyFlashDevice.ID1 = &HB) Then 'ATMEL AT27C040
                    EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_PLLC_X8) 'WE becomes A18 and CE becomes WE
                    Me.MyAdapter = MEM_PROTOCOL.EPROM_PLLC_X8
                ElseIf (MyFlashDevice.MFG_CODE = &H89 AndAlso MyFlashDevice.ID1 = &HB8) Then 'Intel 28F512
                    EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_INTEL_X8)
                    Me.MyAdapter = MEM_PROTOCOL.EPROM_INTEL_X8
                Else
                    EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_X8) 'In case detect was on X16
                    Me.MyAdapter = MEM_PROTOCOL.EPROM_X8
                End If
                FCUSB_IF.PrintConsole(wr_mode_supported & ": EPROM (8-bit)")
            End If
        Else
            FCUSB_IF.PrintConsole("Unable to automatically detect EPROM/OTP device")
            Return False
        End If
        If (MyFlashDevice.MFG_CODE = &H89 AndAlso MyFlashDevice.ID1 = &HB8) Then 'Intel 28F512
            Me.EEPROM_TYPE = EPROM_UNIQUE.AN28F512
        ElseIf (MyFlashDevice.MFG_CODE = &HC2 AndAlso MyFlashDevice.ID1 = &H6B) Then 'MX29F1615
            Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615
        ElseIf (MyFlashDevice.MFG_CODE = &H20 AndAlso MyFlashDevice.ID1 = &HB1) Then 'M27C160
            Me.EEPROM_TYPE = EPROM_UNIQUE.M27C160
        ElseIf (MyFlashDevice.MFG_CODE = &H20 AndAlso MyFlashDevice.ID1 = &HB2) Then 'M27C800
            Me.EEPROM_TYPE = EPROM_UNIQUE.M27C800
        ElseIf (MyFlashDevice.MFG_CODE = &H20 AndAlso MyFlashDevice.ID1 = &H42) Then 'M27C801
            Me.EEPROM_TYPE = EPROM_UNIQUE.M27C801
        ElseIf (MyFlashDevice.MFG_CODE = &H20 AndAlso MyFlashDevice.ID1 = &H5) Then 'M27C1001
            Me.EEPROM_TYPE = EPROM_UNIQUE.M27C1001
        Else
            Me.EEPROM_TYPE = EPROM_UNIQUE.EverythingElse
        End If
        FCUSB_IF.PrintConsole("EPROM successfully detected!")
        FCUSB_IF.PrintConsole("EPROM device: " & MyFlashDevice.NAME & ", size: " & Format(MyFlashDevice.FLASH_SIZE, "#,###") & " bytes")
        FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_DELAY, Nothing, DirectCast(MyFlashDevice, OTP_EPROM).HW_DELAY)

        If (Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615) Then 'MXIC MX29F1615
            EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_MXIC_X16)
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISCHARGE)
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'QOD just in case
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_5V) 'VPP connects to BYTE# = HIGH means we are in X16 mode
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE) 'Must enable VPP for BYTEvpp=HIGH(5V); CLE=HIGH
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW) 'Generally goes to CE (CE=LOW means Enabled)
            Utilities.Sleep(100) 'Required. We must wait for device to take effect
        End If

        DirectCast(MyFlashDevice, OTP_EPROM).IS_BLANK = True
        'DirectCast(MyFlashDevice, OTP_EPROM).IS_BLANK = EPROM_BlankCheck()
        FCUSB_IF.PrintConsole("EPROM mode ready for operation")
        MyFlashStatus = DeviceStatus.Supported
        Return True
    End Function

    Public Function ReadData(flash_offset As Long, data_count As Integer) As Byte() Implements MemoryDeviceUSB.ReadData
        If (Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615) Then
            Return ReadBulk(CUInt(flash_offset), CInt(data_count))
        Else
            If Me.EEPROM_TYPE = EPROM_UNIQUE.M27C160 OrElse Me.EEPROM_TYPE = EPROM_UNIQUE.M27C800 Then
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_5V)
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE) 'Must enable VPP for BYTEvpp=HIGH(5V)
            ElseIf Me.EEPROM_TYPE = EPROM_UNIQUE.M27C1001 Then
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE)
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            Else
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE)
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            End If
            If (Not Me.MyAdapter = MEM_PROTOCOL.EPROM_PLLC_X8) Then
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW) 'Generally goes to OE (OE=LOW means read)
            End If
            Utilities.Sleep(100) 'Wait!
            Dim data_out() As Byte = ReadBulk(CUInt(flash_offset), CInt(data_count))
            If (Not Me.MyAdapter = MEM_PROTOCOL.EPROM_PLLC_X8) Then
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
            End If
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE)
            Return data_out
        End If
    End Function

    Public Function WriteData(flash_offset As Long, data_to_write() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.WriteData
        Try
            Dim DataToWrite As Integer = data_to_write.Length
            Dim PacketSize As Integer = 2048
            Dim Loops As Integer = CInt(Math.Ceiling(DataToWrite / PacketSize)) 'Calcuates iterations
            For i As Integer = 0 To Loops - 1
                If Params.AbortOperation Then Return False
                Dim BufferSize As Integer = DataToWrite
                If (BufferSize > PacketSize) Then BufferSize = PacketSize
                Dim data_packet(BufferSize - 1) As Byte
                Array.Copy(data_to_write, (i * PacketSize), data_packet, 0, data_packet.Length)
                Dim result As Boolean = WriteBulk(CUInt(flash_offset), data_packet)
                If (Not result) Then Return False
                FCUSB_USB.USB_WaitForComplete() 'Wait for TASK=APP_IDLE
                flash_offset += data_packet.Length
                DataToWrite -= data_packet.Length
            Next
        Catch ex As Exception
        End Try
        Return True
    End Function

    Public Function SectorFind(sector_index As Integer) As Long Implements MemoryDeviceUSB.SectorFind
        Dim base_addr As UInt32 = 0
        If sector_index > 0 Then
            For i As Integer = 0 To sector_index - 1
                base_addr += CUInt(Me.SectorSize(i))
            Next
        End If
        Return base_addr
    End Function

    Public Function SectorCount() As Integer Implements MemoryDeviceUSB.SectorCount
        Return MyFlashDevice.SECTOR_COUNT
    End Function

    Public Function SectorWrite(sector_index As Integer, data() As Byte, Optional Params As WriteParameters = Nothing) As Boolean Implements MemoryDeviceUSB.SectorWrite
        Dim Addr32 As UInteger = CUInt(Me.SectorFind(sector_index))
        Return WriteData(Addr32, data, Params)
    End Function

    Public Function EraseDevice() As Boolean Implements MemoryDeviceUSB.EraseDevice
        If MyFlashDevice.EE_Capable Then 'INTEL 28F512 can self-erase
            If (Me.EEPROM_TYPE = EPROM_UNIQUE.AN28F512) Then
                Dim chip_size As UInt32 = CUInt(MyFlashDevice.FLASH_SIZE)   'BULKERASE function needs to know how many bytes to erase
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE) 'CLE=HIGH
                Utilities.Sleep(200)
                Dim cmd_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CHIPERASE, Nothing, chip_size)
                Utilities.Sleep(8000) '8 seconds (typically takes 6.5 seconds)
                Dim is_complete = FCUSB_USB.USB_WaitForComplete()
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE)
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            ElseIf (Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615) Then 'MXIC MX29F1615
                RaiseEvent PrintConsole("Sending Chip Erase command (may take up to 256 seconds)")
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH) 'CE=HIGH 
                Utilities.Sleep(10)
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
                Utilities.Sleep(100)
                Dim cmd_result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CHIPERASE, Nothing, 0)
                Utilities.Sleep(20)
                Dim is_complete = FCUSB_USB.USB_WaitForComplete()
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
                EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISCHARGE)
                Utilities.Sleep(50)                   'This is how long discharge takes to go from 12V to 5V
                EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_5V) 'VPP connects to BYTE# = HIGH means we are in X16 mode
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)  'CE=LOW
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.OE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
                Utilities.Sleep(10)
                Dim EraseCompleted As Boolean = False
                Dim sw As New Stopwatch
                sw.Start()
                While (sw.Elapsed.Seconds < 256)   'This can take up to 256 seconds (avg is 30 seconds)
                    EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
                    EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
                    Utilities.Sleep(2)
                    Dim sr = ReadMemoryAddress(0)
                    If (sr = &H80) Then
                        sw.Stop()
                        EraseCompleted = True
                        Exit While
                    End If
                End While
                Read_Mode()
                If EraseCompleted Then
                    RaiseEvent PrintConsole(String.Format("Erase successful (completed in {0} seconds)", sw.Elapsed.Seconds))
                Else
                    RaiseEvent PrintConsole("Erase failed!")
                End If
                Return EraseCompleted
            End If
        End If
        Return False
    End Function

    Public Function SectorErase(SectorIndex As Integer) As Boolean Implements MemoryDeviceUSB.SectorErase
        Throw New NotSupportedException()
    End Function

    Private Function EPROM_Detect() As Boolean
        Try
            Dim IDENT_DATA() As Byte
            If Not EXPIO_SETUP_USB(MEM_PROTOCOL.EPROM_X8) Then Return False 'BYTE#=LOW
            Utilities.Sleep(200)
            IDENT_DATA = EPROM_ReadEletronicID_1()
            MyFlashDevice = CType(FCUSB_IF.MyDatabase.FindDevice(IDENT_DATA(0), IDENT_DATA(1), 0, MemoryType.OTP_EPROM), OTP_EPROM)
            If MyFlashDevice IsNot Nothing Then Return True 'Detected!
            IDENT_DATA = EPROM_ReadEletronicID_2()
            MyFlashDevice = CType(FCUSB_IF.MyDatabase.FindDevice(IDENT_DATA(0), IDENT_DATA(1), 0, MemoryType.OTP_EPROM), OTP_EPROM)
            If MyFlashDevice IsNot Nothing Then Return True 'Detected!
            IDENT_DATA = EPROM_ReadEletronicID_3() 'Check for INTEL 28F512
            MyFlashDevice = CType(FCUSB_IF.MyDatabase.FindDevice(IDENT_DATA(0), IDENT_DATA(1), 0, MemoryType.OTP_EPROM), OTP_EPROM)
            If MyFlashDevice IsNot Nothing Then Return True 'Detected!
        Catch ex As Exception
        End Try
        Return False
    End Function

    Private Function EXPIO_SETUP_USB(mode As MEM_PROTOCOL) As Boolean
        Try
            Dim result_data(0) As Byte
            Dim setup_data As UInt32 = mode
            Dim result As Boolean = FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_INIT, result_data, setup_data)
            If Not result Then Return False
            If (result_data(0) = &H17) Then
                Threading.Thread.Sleep(50) 'Give the USB time to change modes
                Return True 'Communication successful
            Else
                Return False
            End If
        Catch ex As Exception
            Return False
        End Try
    End Function

    Private Function EPROM_ReadEletronicID_1() As Byte()
        Dim IDENT_DATA(1) As Byte
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.OE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_RELAY_ON) 'A9=12V and VPP=12V
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE) 'Enables VPP on adapter (CLE=HIGH)
        Utilities.Sleep(100) 'Need this to be somewhat high to allow ID CODE to load
        FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, GetSetupPacket(0, 2, 0), IDENT_DATA, 0)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_RELAY_OFF)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
        If IDENT_DATA(0) = 0 Or IDENT_DATA(1) = 0 Then
        ElseIf IDENT_DATA(0) = 255 Or IDENT_DATA(1) = 255 Then
        Else
            FCUSB_IF.PrintConsole("EPROM IDENT CODE 1 returned MFG: 0x" & Hex(IDENT_DATA(0)) & " and PART 0x" & Hex(IDENT_DATA(1)))
        End If
        Return IDENT_DATA
    End Function

    Private Function EPROM_ReadEletronicID_2() As Byte()
        Dim IDENT_DATA(1) As Byte
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'Disables VPP Pin on Adapter (CLE=LOW)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.OE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'Disables VPP on adapter (CLE=LOW)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_RELAY_ON) 'A9=12V and VPP=0V
        Utilities.Sleep(100) 'Need this to be somewhat high to allow ID CODE to load
        FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, GetSetupPacket(0, 2, 0), IDENT_DATA, 0)
        EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_RELAY_OFF)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
        If IDENT_DATA(0) = 0 Or IDENT_DATA(1) = 0 Then
        ElseIf IDENT_DATA(0) = 255 Or IDENT_DATA(1) = 255 Then
        Else
            FCUSB_IF.PrintConsole("EPROM IDENT CODE 2 returned MFG: 0x" & Hex(IDENT_DATA(0)) & " and PART 0x" & Hex(IDENT_DATA(1)))
        End If
        Return IDENT_DATA
    End Function

    Private Function EPROM_ReadEletronicID_3() As Byte()
        Dim IDENT_DATA(1) As Byte
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.CE0_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
        Utilities.Sleep(100)
        WriteMemoryAddress(&H0, &H90) 'Intel xx28F512
        FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, GetSetupPacket(0, 2, 0), IDENT_DATA, 0)
        WriteMemoryAddress(&H0, &H0)
        EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.CE0_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
        EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
        If IDENT_DATA(0) = 0 Or IDENT_DATA(1) = 0 Then
        ElseIf IDENT_DATA(0) = 255 Or IDENT_DATA(1) = 255 Then
        Else
            FCUSB_IF.PrintConsole("EPROM IDENT CODE 3 returned MFG: 0x" & Hex(IDENT_DATA(0)) & " and PART 0x" & Hex(IDENT_DATA(1)))
        End If
        Return IDENT_DATA
    End Function

    Public Function WriteMemoryAddress(mem_addr As UInt32, mem_data As UInt16) As Boolean
        Dim addr_data(5) As Byte
        addr_data(0) = CByte((mem_addr >> 24) And 255)
        addr_data(1) = CByte((mem_addr >> 16) And 255)
        addr_data(2) = CByte((mem_addr >> 8) And 255)
        addr_data(3) = CByte(mem_addr And 255)
        addr_data(4) = CByte((mem_data >> 8) And 255)
        addr_data(5) = CByte(mem_data And 255)
        Return FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_WRMEMDATA, addr_data)
    End Function

    Public Function ReadMemoryAddress(mem_addr As UInt32) As UInt16
        Dim data_out(1) As Byte
        FCUSB_USB.USB_CONTROL_MSG_IN(USBREQ.EXPIO_RDMEMDATA, data_out, mem_addr)
        Return (CUShort(data_out(1)) << 8) Or data_out(0)
    End Function

    Public Function EPROM_BlankCheck() As Boolean
        FCUSB_IF.PrintConsole("Performing EPROM blank check")
        RaiseEvent SetProgress(0)
        Dim entire_data(CInt(MyFlashDevice.FLASH_SIZE) - 1) As Byte
        Dim BlockCount As Integer = (entire_data.Length \ 8192)
        For i As Integer = 0 To BlockCount - 1
            If FCUSB_IF.ClosingTime Then Return False
            Dim block() As Byte = ReadBulk(CUInt(i * 8191), 8191)
            Array.Copy(block, 0, entire_data, i * 8191, 8191)
            Dim percent As Single = (i \ BlockCount) * 100
            RaiseEvent SetProgress(CInt(Math.Floor(percent)))
        Next
        If Utilities.IsByteArrayFilled(entire_data, 255) Then
            FCUSB_IF.PrintConsole("EPROM device is blank and can be programmed")
            DirectCast(MyFlashDevice, OTP_EPROM).IS_BLANK = True
            Return True
        Else
            FCUSB_IF.PrintConsole("EPROM device is not blank")
            DirectCast(MyFlashDevice, OTP_EPROM).IS_BLANK = False
            Return False
        End If
    End Function

    Public Sub Write_Begin()
        If (Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615) Then
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)      'CE=HIGH 
            Utilities.Sleep(10)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'CLE=OFF (Load switch disabled)
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)     'Keep this part powered up
            Utilities.Sleep(500)                        'Wait 0.5 seconds for VPP to RAMP
        Else
            If (Not Me.MyAdapter = MEM_PROTOCOL.EPROM_PLLC_X8) Then
                EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
            End If
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE) 'CLE=HIGH
            Utilities.Sleep(200)
        End If
    End Sub

    Public Sub Read_Mode()
        If (Me.EEPROM_TYPE = EPROM_UNIQUE.MX29F1615) Then
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_HIGH)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE)
            Utilities.Sleep(100) 'Need to wait for VCC to ramp
            WriteMemoryAddress(&H5555, &HAA)
            WriteMemoryAddress(&H2AAA, &H55)
            WriteMemoryAddress(&H5555, &HF0)        'Read-Mode
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISCHARGE)
            Utilities.Sleep(50)                     'This is how long discharge takes to go from 12V to 5V
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_5V) 'BYTE/VPP = 5V (Word mode)
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.WE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)   'Generally goes to CE (CE=LOW means Enabled)
            Utilities.Sleep(100)                    'Need to wait for 12V to slowly decay to 5V
        ElseIf (Me.EEPROM_TYPE = EPROM_UNIQUE.AN28F512) Then
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_12V)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_ENABLE)
            Utilities.Sleep(100)
            WriteMemoryAddress(&H0, &H0)
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            Utilities.Sleep(100)
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'CLE=LOW
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.OE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW)     'Read mode
        Else
            EXPIO_VPP_CTRL(FCUSB_VPP_CTRL.VPP_DISABLE) 'CLE=LOW
            EXPIO_VPP_SET(FCUSB_VPP_SET.VPP_0V)
            EXPIO_HWCONTROL(FCUSB_HW_IOCTRL.OE_PIN, FCUSB_HW_IOCONFIG.OUTPUT_LOW) 'Read mode
        End If
    End Sub

    Private Function GetSetupPacket(Address As UInt32, Count As UInt32, PageSize As UInt16) As Byte()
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

    Private Function ReadBulk(address As UInt32, count As Integer) As Byte()
        Try
            Dim read_count As Integer = count
            Dim addr_offset As Boolean = False
            If (MyAdapter = MEM_PROTOCOL.EPROM_X16) Then
                If (address Mod 2 = 1) Then
                    addr_offset = True
                    address = (address - 1UI)
                    read_count += 1
                End If
                If (read_count Mod 2 = 1) Then
                    read_count += 1
                End If
            End If
            Dim data_out(read_count - 1) As Byte 'Bytes we want to read
            Dim page_size As UInt16 = 512
            If MyFlashDevice IsNot Nothing Then page_size = MyFlashDevice.PAGE_SIZE
            Dim setup_data() As Byte = GetSetupPacket(address, CUInt(read_count), page_size)
            Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKIN(USBREQ.EXPIO_READDATA, setup_data, data_out, 0)
            If Not result Then Return Nothing
            If addr_offset Then
                Dim new_data(count - 1) As Byte
                Array.Copy(data_out, 1, new_data, 0, new_data.Length)
                data_out = new_data
            Else
                ReDim Preserve data_out(count - 1)
            End If
            Return data_out
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Function WriteBulk(address As UInt32, data_out() As Byte) As Boolean
        Try
            Dim setup_data() As Byte = GetSetupPacket(address, CUInt(data_out.Length), MyFlashDevice.PAGE_SIZE)
            Dim result As Boolean = FCUSB_USB.USB_SETUP_BULKOUT(USBREQ.EXPIO_WRITEDATA, setup_data, data_out, 0)
            Return result
        Catch ex As Exception
        End Try
        Return False
    End Function

    Private Function EXPIO_SETUP_WRITEDATA(mode As E_PARALLEL_WRITEDATA) As Boolean
        Try
            If Not FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_MODE_WRITE, Nothing, mode) Then Return False
        Catch ex As Exception
            Return False
        End Try
        Return True
    End Function

    Private Function EXPIO_HWCONTROL(cmd As FCUSB_HW_IOCTRL, oper As FCUSB_HW_IOCONFIG, Optional hw_opt As FCUSB_HW_OPT = 0) As Boolean
        Dim pin_index As UInt32 = cmd
        Dim io_cfg As UInt32 = oper
        Dim opt As UInt32 = hw_opt
        Dim usb_cmd As UInt32 = (CUInt(opt) << 12) Or (CUInt(io_cfg) << 8) Or pin_index
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CTRL, Nothing, usb_cmd)
        Utilities.Sleep(10)
        Return result
    End Function

    Private Function EXPIO_VPP_CTRL(vpp_opt As FCUSB_VPP_CTRL) As Boolean
        Dim pin_index As UInt32 = FCUSB_HW_IOCTRL.VPP_CTRL
        Dim io_cfg As UInt32 = FCUSB_HW_IOCONFIG.None
        Dim opt As UInt32 = vpp_opt
        Dim usb_cmd As UInt32 = (CUInt(opt) << 12) Or (CUInt(io_cfg) << 8) Or pin_index
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CTRL, Nothing, usb_cmd)
        Utilities.Sleep(10)
        Return result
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

    Private Enum E_DEV_MODE As UInt16
        INTEL_X8 = 2
        EPROM_X8 = 7 '8-BIT EPROM DEVICE
        EPROM_X16 = 8 '16-BIT EPROM DEVICE
    End Enum

    Public Function GetUsbDevice() As FCUSB_DEVICE Implements MemoryDeviceUSB.GetUsbDevice
        Return Me.FCUSB_USB
    End Function

    Public Function GetEraseRequirement() As EraseRequirement Implements MemoryDeviceUSB.GetEraseRequirement
        Return Me.MyFlashDevice.ERASE_REQUIRED
    End Function

    Public Function PageSize() As UInt16 Implements MemoryDeviceUSB.PageSize
        Return MyFlashDevice.PAGE_SIZE
    End Function

    Private Enum EPROM_UNIQUE
        AN28F512
        M27C160
        M27C800
        M27C801
        M27C1001
        MX29F1615
        EverythingElse
    End Enum

End Class

