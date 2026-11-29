Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.SPI
Imports FlashcatUSB.USB

Public Class FcDetectDevice
    Private FCUSB_IF As FlashcatInterface
    Private FCUSB_USB As FCUSB_DEVICE

    Public Event Connected_Event(PRG_IF As MemoryDeviceUSB, block_size As Integer, access As FlashAccess)
    Public Event Connected_Peripheral(MemProgIf As MemoryDeviceUSB, Peripheral As FC_Peripheral)
    Public Event Connected()

    Sub New(parent As FlashcatInterface, usb_dev As FCUSB_DEVICE)
        Me.FCUSB_IF = parent
        Me.FCUSB_USB = usb_dev
    End Sub

    Public Structure DetectParams
        Public SPI_USER As USER_SPI_Parameters
        Public SPI_CLOCK As SPI_SPEED
        Public SQI_CLOCK As SQI_SPEED
        Public SPI_EEPROM As String
        Public PARALLEL_EEPROM As String
        Public PARALLEL_ROM_MBIT As Integer
        Public PARALLEL_ROM_WIDTH As Integer
        Public I2C_INDEX As Integer
        Public I2C_SPEED As I2C_SPEED_MODE
        Public I2C_MEM_ADDRESS As Byte
        Public I2C_DEV_ADDRESS As Byte
        Public NOR_READ_ACCESS As Integer
        Public NOR_WE_PULSE As Integer
        Public NAND_Layout As NandMemLayout
    End Structure

    Public Sub PrintConsoleAndSetStatus(msg As String)
        FCUSB_IF.PrintConsole(msg)
        FCUSB_IF.SetStatus(msg)
    End Sub

    Public Function DetectDevice(Params As DetectParams) As Boolean
        FCUSB_IF.NAND_LayoutTool = New NAND_LAYOUT_TOOL(Params.NAND_Layout)
        Dim m As MemoryDeviceUSB = CreateProgrammer(FCUSB_IF, Me.FCUSB_USB)
        If m Is Nothing Then Return False
        AddHandler m.PrintConsole, AddressOf FCUSB_IF.PrintConsole
        Dim detecting_str = FCUSB_IF.GetResourceString("detecting_device", "Detecting connected Flash device...")
        PrintConsoleAndSetStatus(detecting_str)
        Utilities.Sleep(100) 'Allow time for USB to power up devices
        If FCUSB_IF.Mode = DeviceMode.SPI Then
            Return DetectDevice_SPI(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
            Return DetectDevice_SQI(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_NAND Then
            Return DetectDevice_SPI_NAND(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
            Return DetectDevice_SPI_EEPROM(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.I2C_EEPROM Then
            Return DetectDevice_I2C_EEPROM(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.ONE_WIRE Then
            Return DetectDevice_ONE_WIRE(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.Microwire Then
            Return DetectDevice_Microwire(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.PNOR Then
            Return DetectDevice_PNOR(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.PNAND Then
            Return DetectDevice_PNAND(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.FWH Then
            Return DetectDevice_FWH(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.HyperFlash Then
            Return DetectDevice_HyperFlash(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.EPROM Then
            Return DetectDevice_EPROM(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.P_EEPROM Then
            Return DetectDevice_PEEPROM(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.PRAW Then
            Return DetectDevice_PRAW(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.EMMC Then
            Return DetectDevice_EMMC(m, Params)
        ElseIf FCUSB_IF.Mode = DeviceMode.ATF750C Then
            Return DetectDevice_ATF750C(m, Params)
        Else '(OTHER MODES)
        End If
        Return False
    End Function

    Private Function DetectDevice_SPI(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim SPI_IF As SPI_Programmer = CType(prg_if, SPI_Programmer)
        Dim FCUSB = SPI_IF.GetUsbDevice()
        If FCUSB.HasLogic() Then
            If FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V1_8 Then
                FCUSB_IF.PrintConsole("Initializing SPI device mode (1.8V)")
            ElseIf FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V3_3 Then
                FCUSB_IF.PrintConsole("Initializing SPI device mode (3.3V)")
            End If
        Else
            FCUSB_IF.PrintConsole("Initializing SPI device mode")
        End If
        If Params.SPI_USER.USE_AUTO_DETECT Then
            Dim spi_detecting = FCUSB_IF.GetResourceString("spi_attempting_detect", "Attempting to detect SPI device (auto-detect mode)")
            FCUSB_IF.PrintConsole(spi_detecting)
            SPI_IF.SPIBUS_Setup(SPI_IF.GetMaxSpeed(SPI_SPEED.MHZ_8), FCUSB_IF.MySettings.SPI_MODE)
            If SPI_IF.DeviceInit() Then
                SPI_IF.SPIBUS_Setup(SPI_IF.GetMaxSpeed(Params.SPI_CLOCK), FCUSB_IF.MySettings.SPI_MODE)
                SPI_IF.SPI_FASTREAD = FCUSB_IF.MySettings.SPI_FASTREAD
                Dim block_size As Integer = 65536
                If FCUSB.HasLogic() Then block_size = 262144
                RaiseEvent Connected_Event(prg_if, block_size, FlashAccess.ReadWriteErase)
                Dim spi_msg1 = FCUSB_IF.GetResourceString("spi_detected_spi", "Detected SPI Flash on high-speed SPI port")
                Dim spi_msg2 = FCUSB_IF.GetResourceString("spi_set_clock", "Setting SPI clock to: {0}")
                Dim spi_clock_str = (SPI_IF.GetMaxSpeed(Params.SPI_CLOCK) / 1000000).ToString & " Mhz"
                FCUSB_IF.PrintConsole(String.Format(spi_msg2, spi_clock_str))
                PrintConsoleAndSetStatus(spi_msg1) '"Detected SPI Flash on high-speed SPI port" 
                Return True
            Else
                Select Case SPI_IF.MyFlashStatus
                    Case DeviceStatus.NotDetected
                        Dim mem_not_detected = FCUSB_IF.GetResourceString("spi_not_detected", "Flash memory not detected on SPI NOR mode")
                        PrintConsoleAndSetStatus(mem_not_detected)
                    Case DeviceStatus.NotSupported
                        Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                        PrintConsoleAndSetStatus(mem_not_supported)
                End Select
            End If
        Else 'We are using a specified device
            Dim UserDefinedFlash As New SPI_NOR("USER_SPECIFIED", VCC_IF.SERIAL_3V, Params.SPI_USER.FLASH_SIZE, 0, 0US)
            UserDefinedFlash.OP_COMMANDS.READ = Params.SPI_USER.CMD_READ
            UserDefinedFlash.OP_COMMANDS.FAST_READ = Params.SPI_USER.CMD_FAST_READ
            UserDefinedFlash.OP_COMMANDS.PROG = Params.SPI_USER.CMD_PROG
            UserDefinedFlash.OP_COMMANDS.SE = Params.SPI_USER.CMD_SE
            UserDefinedFlash.OP_COMMANDS.WREN = Params.SPI_USER.CMD_WREN
            UserDefinedFlash.OP_COMMANDS.BE = Params.SPI_USER.CMD_BE
            UserDefinedFlash.OP_COMMANDS.RDSR = Params.SPI_USER.CMD_RDSR
            UserDefinedFlash.OP_COMMANDS.WRSR = Params.SPI_USER.CMD_WRSR
            UserDefinedFlash.OP_COMMANDS.EWSR = Params.SPI_USER.CMD_EWSR
            UserDefinedFlash.ADDRESSBITS = Params.SPI_USER.ADDRESSBITS
            UserDefinedFlash.ERASE_SIZE = Params.SPI_USER.ERASE_SIZE
            UserDefinedFlash.ERASE_REQUIRED = DirectCast(Params.SPI_USER.ERASE_REQUIRED, EraseRequirement)
            UserDefinedFlash.PAGE_SIZE = CUShort(Params.SPI_USER.PAGE_SIZE)
            UserDefinedFlash.PAGE_SIZE_EXTENDED = CUShort(Params.SPI_USER.PAGE_SIZE_EXTENDED)
            UserDefinedFlash.ProgramMode = CType(Params.SPI_USER.PROG_MODE, SPI_PROG)
            UserDefinedFlash.SEND_EWSR = Params.SPI_USER.SEND_EWSR
            SPI_IF.MyFlashDevice = UserDefinedFlash
            SPI_IF.MyFlashStatus = DeviceStatus.Supported
            RaiseEvent Connected_Event(prg_if, 65536, FlashAccess.ReadWriteErase)
            Dim mem_not_supported = FCUSB_IF.GetResourceString("spi_set_clock", "Setting SPI clock to: {0}")
            Dim spi_clock_str = (SPI_IF.GetMaxSpeed(Params.SPI_CLOCK) / 1000000).ToString & " Mhz"
            PrintConsoleAndSetStatus(String.Format(mem_not_supported, spi_clock_str))
            Return True
        End If
        Return False
    End Function

    Private Function DetectDevice_SQI(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim SQI_IF As SQI_Programmer = CType(prg_if, SQI_Programmer)
        Dim FCUSB = SQI_IF.GetUsbDevice()
        If FCUSB.HasLogic() Then
            If FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V1_8 Then
                FCUSB_IF.PrintConsole("Initializing QUAD SPI device mode (1.8V)")
            ElseIf FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V3_3 Then
                FCUSB_IF.PrintConsole("Initializing QUAD SPI device mode (3.3V)")
            End If
        Else
            FCUSB_IF.PrintConsole("Initializing QUAD SPI device mode")
        End If
        SQI_IF.SQIBUS_Setup(SQI_IF.GetMaxSpeed(SQI_SPEED.MHZ_10))
        If SQI_IF.DeviceInit() Then
            SQI_IF.SQIBUS_Setup(SQI_IF.GetMaxSpeed(Params.SQI_CLOCK))
            Dim packet_size As Integer = 16384
            If FCUSB.HasLogic() AndAlso (Params.SQI_CLOCK > SQI_SPEED.MHZ_10) Then
                If SQI_IF.SQI_DEVICE_MODE = SQI_IO_MODE.QUAD_ONLY Then
                    packet_size = 524288 'I feel the need... the need for speed
                ElseIf SQI_IF.SQI_DEVICE_MODE = SQI_IO_MODE.SPI_QUAD Then
                    packet_size = 524288
                ElseIf SQI_IF.SQI_DEVICE_MODE = SQI_IO_MODE.DUAL_ONLY Then
                    packet_size = 262144
                ElseIf SQI_IF.SQI_DEVICE_MODE = SQI_IO_MODE.SPI_DUAL Then
                    packet_size = 262144
                Else
                    packet_size = 131072
                End If
            End If
            RaiseEvent Connected_Event(prg_if, packet_size, FlashAccess.ReadWriteErase)
            Dim mem_not_supported = FCUSB_IF.GetResourceString("spi_detected_sqi", "Detected SPI Flash on SQI port")
            PrintConsoleAndSetStatus(mem_not_supported)
            Return True
        Else
            Select Case SQI_IF.MyFlashStatus
                Case DeviceStatus.NotDetected
                    Dim mem_not_supported = FCUSB_IF.GetResourceString("spi_not_detected", "Unable to detect to SPI NOR Flash device")
                    PrintConsoleAndSetStatus(mem_not_supported)
                Case DeviceStatus.NotSupported
                    Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                    PrintConsoleAndSetStatus(mem_not_supported)
            End Select
        End If
        Return False
    End Function

    Private Function DetectDevice_SPI_NAND(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim SNAND_IF As SPINAND_Programmer = CType(prg_if, SPINAND_Programmer)
        Dim FCUSB = SNAND_IF.GetUsbDevice()
        If FCUSB.HasLogic() Then
            If FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V1_8 Then
                FCUSB_IF.PrintConsole("Initializing SPI NAND device mode (1.8V)")
            ElseIf FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V3_3 Then
                FCUSB_IF.PrintConsole("Initializing SPI NAND device mode (3.3V)")
            End If
        Else
            FCUSB_IF.PrintConsole("Initializing SPI NAND device mode")
        End If
        SNAND_IF.MAX_CLOCK = FCUSB_IF.MySettings.SPI_CLOCK_MAX
        SNAND_IF.BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode
        SNAND_IF.DisableECC = FCUSB_IF.MySettings.SPI_NAND_DISABLE_ECC
        SNAND_IF.NAND_Preserve = FCUSB_IF.MySettings.NAND_Preserve
        If SNAND_IF.DeviceInit() Then
            If FCUSB_IF.MySettings.ECC_FEATURE_ENABLED Then SNAND_IF.ECC_Init(prg_if)
            RaiseEvent Connected_Event(prg_if, 65536, FlashAccess.ReadWriteErase)
            Dim spi_msg1 = FCUSB_IF.GetResourceString("spi_nand_detected", "Successfully detected SPI NAND Flash device")
            Dim spi_msg2 = FCUSB_IF.GetResourceString("spi_set_clock", "Setting SPI clock to: {0}")
            Dim spi_msg3 = (SNAND_IF.GetMaxSpeed(SNAND_IF.MAX_CLOCK) / 1000000).ToString & " Mhz"
            FCUSB_IF.PrintConsole(spi_msg1)
            FCUSB_IF.PrintConsole(String.Format(spi_msg2, spi_msg3))
            Return True
        Else
            Select Case SNAND_IF.MyFlashStatus
                Case DeviceStatus.NotDetected
                    Dim spi_msg = FCUSB_IF.GetResourceString("spi_nand_unable_to_detect", "Unable to detect SPI NAND Flash device")
                    PrintConsoleAndSetStatus(spi_msg)
                Case DeviceStatus.NotSupported
                    Dim spi_msg = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                    PrintConsoleAndSetStatus(spi_msg)
            End Select
        End If
        Return False
    End Function

    Private Function DetectDevice_SPI_EEPROM(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim SPI_IF As SPI_Programmer = CType(prg_if, SPI_Programmer)
        FCUSB_IF.PrintConsole("Initializing SPI EEPROM device mode")
        If Not SPI_IF.SPIEEPROM_Configure(SPI_IF, Params.SPI_EEPROM) Then
            FCUSB_IF.PrintConsole("ERROR: SPI EEPROM not configured correctly")
            Return False
        End If
        Dim default_access As FlashAccess = FlashAccess.ReadWriteErase
        If SPI_IF.MyFlashDevice.ERASE_REQUIRED = EraseRequirement.NotRequired Then
            default_access = FlashAccess.ReadWrite
        End If
        RaiseEvent Connected_Event(prg_if, 1024, default_access)
        Utilities.Sleep(100) 'Wait for device to be configured
        Dim status = FCUSB_IF.GetResourceString("spi_eeprom_cfg", "Configured to use SPI EEPROM device")
        PrintConsoleAndSetStatus(status)
        Return True
    End Function

    Private Function DetectDevice_I2C_EEPROM(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim I2C_IF As I2C_Programmer = CType(prg_if, I2C_Programmer)
        FCUSB_IF.PrintConsole("Initializing I2C EEPROM device mode")
        If (Params.I2C_INDEX = -1) Then
            FCUSB_IF.PrintConsole("I2C EEPROM device not selected")
            Return False
        End If
        I2C_IF.SelectDeviceIndex(Params.I2C_INDEX)
        I2C_IF.SPEED = Params.I2C_SPEED
        Dim I2C_Device = DirectCast(I2C_IF.GetDevice(), I2C_DEVICE)
        If I2C_Device.DeviceType = I2CDeviceType.EEPROM Then
            I2C_IF.ADDRESS = Params.I2C_MEM_ADDRESS
        Else
            I2C_IF.ADDRESS = Params.I2C_DEV_ADDRESS
        End If
        If Not I2C_IF.DeviceInit() Then Return False
        If I2C_Device.DeviceType = I2CDeviceType.EEPROM Then
            Dim i2c_msg1 = FCUSB_IF.GetResourceString("i2c_attempt_detect", "Attempting to detect I2C EEPROM device")
            Dim i2c_msg2 = FCUSB_IF.GetResourceString("i2c_addr_byte", "I2C Address byte: 0x{0}")
            Dim i2c_msg3 = FCUSB_IF.GetResourceString("i2c_eeprom_size", "I2C EEPROM device size: {0} bytes")
            FCUSB_IF.PrintConsole(i2c_msg1)
            FCUSB_IF.PrintConsole(String.Format(i2c_msg2, I2C_IF.ADDRESS.ToString("X")))
            FCUSB_IF.PrintConsole(String.Format(i2c_msg3, Format(I2C_IF.DeviceSize, "#,##0")))
        Else
            Dim i2c_msg2 = FCUSB_IF.GetResourceString("i2c_addr_byte", "I2C Address byte: 0x{0}")
            FCUSB_IF.PrintConsole(String.Format(i2c_msg2, Hex(FCUSB_IF.MySettings.I2C_DEV_ADDRESS)))
        End If
        Dim i2c_speed_str = FCUSB_IF.GetResourceString("i2c_protocol_speed", "I2C protocol speed")
        Select Case Params.I2C_SPEED
            Case I2C_SPEED_MODE._50kHz
                FCUSB_IF.PrintConsole(i2c_speed_str & ": 50 kHz")
            Case I2C_SPEED_MODE._100kHz
                FCUSB_IF.PrintConsole(i2c_speed_str & ": 100 kHz")
            Case I2C_SPEED_MODE._400kHz
                FCUSB_IF.PrintConsole(i2c_speed_str & ": 400 kHz")
            Case I2C_SPEED_MODE._1MHz
                FCUSB_IF.PrintConsole(i2c_speed_str & ": 1 MHz (Fm+)")
        End Select
        If I2C_IF.IsConnected() AndAlso I2C_Device.DeviceType = I2CDeviceType.EEPROM Then
            RaiseEvent Connected_Event(prg_if, 512, FlashAccess.ReadWriteErase)
            Dim i2c_detected_str = FCUSB_IF.GetResourceString("i2c_detected", "I2C EEPROM detected and ready for operation")
            PrintConsoleAndSetStatus(i2c_detected_str)
            Return True
        ElseIf I2C_IF.IsConnected() AndAlso I2C_Device.DeviceType = I2CDeviceType.Skyworks Then
            PrintConsoleAndSetStatus("I2C Master interface ready for operation")
            If I2C_IF.Skyworks_Si514() Then
                RaiseEvent Connected_Peripheral(I2C_IF, FC_Peripheral.Skyworks_Si514)
            End If
        Else
            If I2C_Device.DeviceType = I2CDeviceType.EEPROM Then
                Dim i2c_notdetected_str = FCUSB_IF.GetResourceString("i2c_not_detected", "I2C EEPROM not detected")
                PrintConsoleAndSetStatus(i2c_notdetected_str)
            ElseIf I2C_Device.DeviceType = I2CDeviceType.Skyworks Then
                PrintConsoleAndSetStatus("Skyworks Si514 not detected")
            End If
        End If
        Return False
    End Function

    Private Function DetectDevice_ONE_WIRE(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        FCUSB_IF.PrintConsole("Initializing 1-Wire device mode")
        Dim SWI_PROG As SWI_Programmer = CType(prg_if, SWI_Programmer)
        Dim FCUSB = SWI_PROG.GetUsbDevice()
        SWI_PROG.ADDRESS = FCUSB_IF.MySettings.SWI_ADDRESS
        If SWI_PROG.DeviceInit() Then
            RaiseEvent Connected_Event(prg_if, 128, FlashAccess.ReadWrite)
            Return True
        Else
            PrintConsoleAndSetStatus("1-wire device not detected")
        End If
        Return False
    End Function

    Private Function DetectDevice_Microwire(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        FCUSB_IF.PrintConsole("Initializing Microwire device mode")
        Dim MICRO_PROG As Microwire_Programmer = CType(prg_if, Microwire_Programmer)
        MICRO_PROG.ORGANIZATION = FCUSB_IF.MySettings.S93_DEVICE_ORG
        MICRO_PROG.DEVICE_SELECT = FCUSB_IF.MySettings.S93_DEVICE
        If MICRO_PROG.DeviceInit() Then
            RaiseEvent Connected_Event(prg_if, 256, FlashAccess.ReadWriteErase)
            Return True
        Else
            PrintConsoleAndSetStatus("Microwire device not detected")
        End If
        Return False
    End Function

    Private Function DetectDevice_PNOR(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim PNOR_IF As PARALLEL_NOR = CType(prg_if, PARALLEL_NOR)
        Dim FCUSB = PNOR_IF.GetUsbDevice()
        FCUSB_IF.PrintConsole("Initializing Parallel NOR device mode")
        Utilities.Sleep(150) 'Wait for IO board vcc to charge
        PNOR_IF.MULTI_CE = FCUSB_IF.MySettings.MULTI_CE
        If FCUSB_IF.MySettings.NOR_X8_MODE = 0 Then
            PNOR_IF.X8_MODE_ONLY = False
            PNOR_IF.X16_USE_DQ0_7_ONLY = False
        ElseIf FCUSB_IF.MySettings.NOR_X8_MODE = 1 Then
            PNOR_IF.X8_MODE_ONLY = True
            PNOR_IF.X16_USE_DQ0_7_ONLY = False
        ElseIf FCUSB_IF.MySettings.NOR_X8_MODE = 2 Then
            PNOR_IF.X8_MODE_ONLY = False
            PNOR_IF.X16_USE_DQ0_7_ONLY = True
        End If
        PNOR_IF.DeviceInit()
        Select Case PNOR_IF.MyFlashStatus
            Case DeviceStatus.Supported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_flash_supported", "Flash device successfully detected and ready for operation")
                PrintConsoleAndSetStatus(mem_not_supported)
                Dim default_access As FlashAccess = FlashAccess.ReadWriteErase
                If Not PNOR_IF.ERASE_ALLOWED Then default_access = FlashAccess.ReadWrite
                If FCUSB.HWBOARD = FCUSB_BOARD.Mach1 Then
                    RaiseEvent Connected_Event(prg_if, 262144, default_access)
                    PNOR_IF.EXPIO_SETTIMING(Params.NOR_READ_ACCESS, Params.NOR_WE_PULSE)
                Else
                    RaiseEvent Connected_Event(prg_if, 16384, default_access)
                End If
                Return True
            Case DeviceStatus.NotSupported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotDetected
                Dim mem_not_supported = FCUSB_IF.GetResourceString("ext_not_detected", "Flash device not detected in Parallel I/O mode")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.ExtIoNotConnected
                Dim mem_not_supported = FCUSB_IF.GetResourceString("ext_board_not_detected", "Unable to connect to the Parallel I/O boar")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotCompatible
                PrintConsoleAndSetStatus("Flash memory is not compatible with this FlashcatUSB programmer model")
        End Select
        Return False
    End Function

    Private Function DetectDevice_PNAND(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim PNAND_IF As PNAND_Programmer = CType(prg_if, PNAND_Programmer)
        Dim FCUSB = PNAND_IF.GetUsbDevice()
        FCUSB_IF.PrintConsole("Initializing Parallel NAND device mode")
        Utilities.Sleep(150) 'Wait for IO board vcc to charge
        PNAND_IF.BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode
        PNAND_IF.UseRBx = FCUSB_IF.MySettings.NAND_UseRBx
        PNAND_IF.Clock = FCUSB_IF.MySettings.NAND_Speed
        PNAND_IF.PreserveAreas = FCUSB_IF.MySettings.NAND_Preserve
        PNAND_IF.ChipSelect = FCUSB_IF.MySettings.NAND_CE_SELECT
        PNAND_IF.DeviceInit()
        Select Case PNAND_IF.MyFlashStatus
            Case DeviceStatus.Supported
                Dim mem_supported = FCUSB_IF.GetResourceString("mem_flash_supported", "Flash device successfully detected and ready for operation")
                PrintConsoleAndSetStatus(mem_supported)
                If FCUSB_IF.MySettings.ECC_FEATURE_ENABLED Then PNAND_IF.ECC_Init(prg_if)
                If (PNAND_IF.MyAdapter = MEM_PROTOCOL.NAND_X16_ASYNC) Then
                    If FCUSB.HWBOARD = FCUSB_BOARD.Mach1 Then
                        RaiseEvent Connected_Event(prg_if, 524288, FlashAccess.ReadWriteErase)
                    Else
                        RaiseEvent Connected_Event(prg_if, 65536, FlashAccess.ReadWriteErase)
                    End If
                ElseIf (PNAND_IF.MyAdapter = MEM_PROTOCOL.NAND_X8_ASYNC) Then
                    If FCUSB.HWBOARD = FCUSB_BOARD.Mach1 Then
                        RaiseEvent Connected_Event(prg_if, 524288, FlashAccess.ReadWriteErase)
                    Else
                        RaiseEvent Connected_Event(prg_if, 65536, FlashAccess.ReadWriteErase)
                    End If
                End If
                Return True
            Case DeviceStatus.NotSupported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotDetected
                Dim status = FCUSB_IF.GetResourceString("ext_not_detected", "Flash device not detected in Parallel I/O mode")
                PrintConsoleAndSetStatus(status)
            Case DeviceStatus.ExtIoNotConnected
                Dim status = FCUSB_IF.GetResourceString("ext_board_not_detected", "Unable to connect to the Parallel I/O board")
                PrintConsoleAndSetStatus(status)
            Case DeviceStatus.NotCompatible
                PrintConsoleAndSetStatus("Flash memory is not compatible with this FlashcatUSB programmer model")
        End Select
        Return False
    End Function

    Private Function DetectDevice_PEEPROM(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim PNOR_IF As PARALLEL_NOR = CType(prg_if, PARALLEL_NOR)
        FCUSB_IF.PrintConsole("Initializing Parallel EEPROM device mode")
        Utilities.Sleep(150) 'Wait for IO board vcc to charge
        Dim all_eeprom_devices() As P_NOR = FCUSB_IF.MyDatabase.GetDevices_PARALLEL_EEPROM()
        Dim eeprom As P_NOR = Nothing
        For Each ee_dev In all_eeprom_devices
            If ee_dev.NAME.Equals(Params.PARALLEL_EEPROM) Then
                eeprom = ee_dev
            End If
        Next
        If eeprom Is Nothing Then Return False
        If PNOR_IF.EEPROM_Init(eeprom) Then
            RaiseEvent Connected_Event(prg_if, 4096, FlashAccess.ReadWriteErase)
            PrintConsoleAndSetStatus("Configured to use PARALLEL EEPROM device")
            Return True
        Else
            Return False
        End If
    End Function

    Private Function DetectDevice_FWH(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim FWH_IF As FWH_Programmer = CType(prg_if, FWH_Programmer)
        FCUSB_IF.PrintConsole("Initializing FWH device mode")
        FWH_IF.DeviceInit()
        Select Case FWH_IF.MyFlashStatus
            Case DeviceStatus.Supported
                RaiseEvent Connected_Event(prg_if, 4096, FlashAccess.ReadWriteErase)
                Return True
            Case DeviceStatus.NotSupported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotDetected
                PrintConsoleAndSetStatus("FWH device not detected")
        End Select
        Return False
    End Function

    Private Function DetectDevice_HyperFlash(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim HF_IF As HF_Programmer = CType(prg_if, HF_Programmer)
        Dim FCUSB = HF_IF.GetUsbDevice()
        If FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V1_8 Then
            FCUSB_IF.PrintConsole("Initializing HyperFlash device mode (1.8V)")
        ElseIf FCUSB.CurrentVCC = FCUSB_DEVICE.Voltage.V3_3 Then
            FCUSB_IF.PrintConsole("Initializing HyperFlash device mode (3.3V)")
        End If
        Utilities.Sleep(250) 'Wait for IO board vcc to charge
        HF_IF.DeviceInit()
        Select Case HF_IF.MyFlashStatus
            Case DeviceStatus.Supported
                RaiseEvent Connected_Event(prg_if, 262144, FlashAccess.ReadWriteErase)
                Return True
            Case DeviceStatus.NotSupported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotDetected
                PrintConsoleAndSetStatus("HyperFlash device not detected")
        End Select
        Return False
    End Function

    Private Function DetectDevice_EPROM(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        FCUSB_IF.PrintConsole("Initializing EPROM/OTP device mode")
        If prg_if.DeviceInit() Then
            If DirectCast(prg_if.GetDevice(), OTP_EPROM).EE_Capable Then
                RaiseEvent Connected_Event(prg_if, 16384, FlashAccess.ReadWriteErase)
            Else
                RaiseEvent Connected_Event(prg_if, 16384, FlashAccess.ReadWriteOnce)
            End If
            Return True
        Else
            PrintConsoleAndSetStatus("EPROM device not detected")
        End If
        Return False
    End Function

    Private Function DetectDevice_EMMC(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim EMMC_IF As EMMC_Programmer = CType(prg_if, EMMC_Programmer)
        FCUSB_IF.PrintConsole("Initializing eMMC device mode")
        Dim CurrentVoltage As FCUSB_DEVICE.Voltage = FCUSB_USB.CurrentVCC
        prg_if.GetUsbDevice().USB_VCC_ON(CurrentVoltage)
        Utilities.Sleep(250) 'Wait for IO board vcc to charge
        EMMC_IF.DeviceInit()
        Select Case EMMC_IF.MyFlashStatus
            Case DeviceStatus.Supported
                RaiseEvent Connected_Event(prg_if, 524288, FlashAccess.ReadWriteErase) '1024 pages (512 byte each)
                Return True
            Case DeviceStatus.NotSupported
                Dim mem_not_supported = FCUSB_IF.GetResourceString("mem_not_supported", "Flash memory detected but not found in Flash library")
                PrintConsoleAndSetStatus(mem_not_supported)
            Case DeviceStatus.NotDetected
                PrintConsoleAndSetStatus("eMMC device not detected")
        End Select
        Return False
    End Function

    Private Function DetectDevice_ATF750C(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim GAL_IF As GAL_Programmer = CType(prg_if, GAL_Programmer)
        FCUSB_IF.PrintConsole("Initializing ATF750C device mode")
        GAL_IF.SelectDevice("ATF750C")
        GAL_IF.DeviceInit()
        RaiseEvent Connected_Peripheral(GAL_IF, FC_Peripheral.CPLD_ATF750C)
        PrintConsoleAndSetStatus("ATF750C Device Mode Ready")
        Return True
    End Function

    Private Function DetectDevice_PRAW(prg_if As MemoryDeviceUSB, Params As DetectParams) As Boolean
        Dim mem_ind As Integer = FCUSB_IF.MySettings.PARALLEL_RAW_INDEX
        Dim mem_type As E_RAW_TYPE = CType(FCUSB_IF.MySettings.PARALLEL_RAW_TYPE, E_RAW_TYPE)
        Dim PROM_IF As RAW_Programmer = CType(prg_if, RAW_Programmer)
        Dim FCUSB = PROM_IF.GetUsbDevice()
        FCUSB_IF.PrintConsole("Initializing Parallel ROM/RAM device mode")
        Dim ROMs() = FCUSB_IF.MyDatabase.GetFlashDevices(MemoryType.PARALLEL_RAW)
        Dim MyRawProg = DirectCast(ROMs(mem_ind), P_RAW)
        PROM_IF.SelectDevice(MyRawProg, mem_type)
        PROM_IF.DeviceInit()
        Dim default_access As FlashAccess
        If mem_type = E_RAW_TYPE.ROM Then
            default_access = FlashAccess.ReadOnly
        ElseIf mem_type = E_RAW_TYPE.RAM Then
            default_access = FlashAccess.ReadWrite
        End If
        If (FCUSB.HWBOARD = FCUSB_BOARD.Mach1) Then
            RaiseEvent Connected_Event(prg_if, 65536, default_access)
            If (mem_type = E_RAW_TYPE.ROM) Then
                PROM_IF.EXPIO_SETTIMING(200, 125) '200ns (read access) and 125ns (we pulse) are good default values
            ElseIf (mem_type = E_RAW_TYPE.RAM) Then
                PROM_IF.EXPIO_SETTIMING(40, 20)
            End If
        Else 'XPORT
            RaiseEvent Connected_Event(prg_if, 16384, default_access)
        End If
        Utilities.Sleep(100) 'Wait for device to be configured
        PrintConsoleAndSetStatus("Configured to use PARALLEL ROM/RAM device")
        Return True
    End Function


End Class
