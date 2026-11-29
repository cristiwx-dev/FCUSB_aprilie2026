'COPYRIGHT EMBEDDED COMPUTERS LLC 2024 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCATUSB PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Option Strict On

Imports System.Threading
Imports FlashcatUSB.FcDetectDevice
Imports FlashcatUSB.FlashcatFwLogic
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.MemControl
Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.USB

Public Module MainApp
    Public MyLocation As String
    Public WithEvents ScriptProcessor As New EC_ScriptEngine.Processor
    Public WithEvents ScriptExt As ScriptExtension
    Public WithEvents USBCLIENT As HostClient
    Public WithEvents FCUSB_IF As New FlashcatInterface
    Public Platform As String
    Private FcMutex As Mutex
    Public MyConsole As ConsoleMode

    Public CUSTOM_SPI_DEV As SPI_NOR

    Sub Main(ParamArray args() As String)
        Try 'This makes it only allow one instance
            Dim created As Boolean = False
            FcMutex = New Mutex(False, "FCUSB", created)
            If Not FcMutex.WaitOne(0, False) Then
                FcMutex = Nothing
                Exit Sub
            End If
        Catch ex As Exception
            Exit Sub
        End Try
        MyLocation = Reflection.Assembly.GetEntryAssembly().FullName

        Thread.CurrentThread.CurrentUICulture = Globalization.CultureInfo.CreateSpecificCulture("en-US")
        Thread.CurrentThread.CurrentCulture = Globalization.CultureInfo.CreateSpecificCulture("en-US")

        CUSTOM_SPI_DEV = New SPI_NOR("User-defined", VCC_IF.SERIAL_3V, 1048576, 0, 0)
        Thread.CurrentThread.Name = "rootApp"
        Platform = Environment.OSVersion.Platform & " (" & Utilities.GetOsBitsString() & ")"

        FCUSB_IF.MyResourceManager = My.Resources.english.ResourceManager
        FCUSB_IF.MySettings = New FlashcatSettings(SettingsMode.FromIniFile)
        FCUSB_IF.MyDatabase = New FlashDatabase
        'FCUSB_IF.Mode = Nothing

        LoadLanguageSetting()

        Dim licensed_to = FCUSB_IF.MySettings.LICENSED_TO
        Dim exp = FCUSB_IF.MySettings.LICENSE_EXP
        Dim key = FCUSB_IF.MySettings.LICENSE_KEY
        Dim crc = FCUSB_IF.MySettings.LICENSE_CRC
        LicenseSystem_Init(key, licensed_to, exp, crc)

        ScriptExt = New ScriptExtension(ScriptProcessor, FCUSB_IF)
        USBCLIENT = New HostClient()
        USBCLIENT.StartService()

        'Dim arg_list As New List(Of String)
        'arg_list.Add("-DETECT")
        'arg_list.Add("-PNAND")

        'arg_list.Add("-SCRIPT")
        'arg_list.Add("-FILE")
        'arg_list.Add("NavTool.fcs")
        'arg_list.Add("-LOG")
        'arg_list.Add("status.txt")
        'arg_list.Add("-EXIT")

        'arg_list.Add("-COMPARE")
        'arg_list.Add("-SPI")
        'arg_list.Add("-FILE")
        'arg_list.Add("ewj.bin")
        'arg_list.Add("-LOG")
        'arg_list.Add("status.txt")
        'arg_list.Add("-EXIT")

        'args = arg_list.ToArray()

        MyConsole = New ConsoleMode()
        MyConsole.Start(args)
        AppClosing()
    End Sub

    Private Sub LoadLanguageSetting()
        Select Case FCUSB_IF.MySettings.LanguageName.ToUpper()
            Case "ENGLISH"
                FCUSB_IF.LoadLanguage(My.Resources.english.ResourceManager)
            Case "SPANISH"
                FCUSB_IF.LoadLanguage(My.Resources.spanish.ResourceManager)
            Case "FRENCH"
                FCUSB_IF.LoadLanguage(My.Resources.french.ResourceManager)
            Case "PORTUGUESE"
                FCUSB_IF.LoadLanguage(My.Resources.portuguese.ResourceManager)
            Case "RUSSIAN"
                FCUSB_IF.LoadLanguage(My.Resources.russian.ResourceManager)
            Case "CHINESE"
                FCUSB_IF.LoadLanguage(My.Resources.chinese.ResourceManager)
            Case "ITALIAN"
                FCUSB_IF.LoadLanguage(My.Resources.italian.ResourceManager)
            Case "GERMAN"
                FCUSB_IF.LoadLanguage(My.Resources.german.ResourceManager)
            Case Else
                FCUSB_IF.LoadLanguage(My.Resources.english.ResourceManager)
        End Select
    End Sub

    Public Sub PrintConsole(msg As String)
        If FCUSB_IF.ClosingTime Then Exit Sub
        MyConsole.PrintConsole(msg)
    End Sub

    Public Sub SetStatus(message As String)
        'GUI.SetStatus(message)
    End Sub

    Public Sub PrintConsoleAndStatus(message As String)
        If FCUSB_IF.ClosingTime Then Exit Sub
        'GUI.PrintConsole(message)
        'GUI.SetStatus(message)
    End Sub

#Region "USB CONNECTED EVENTS"
    'Called when the device connects to USB
    Private Sub OnUsbDevice_Connected(usb_dev As FCUSB_DEVICE) Handles USBCLIENT.DeviceConnected
        If Not FCUSB_IF.AddDevice(usb_dev, False) Then Exit Sub
        'GUI?.SetConnectionStatus()
        Dim FcFw As New FlashcatFirmware(FCUSB_IF, usb_dev)
        Dim connected_fw_ver = FCUSB_IF.GetResourceString("connected_fw_ver", "Connected to {0}, firmware version: {1}")
        Dim fw_str As String = usb_dev.FW_VERSION()
        Select Case usb_dev.HWBOARD
            Case FCUSB_BOARD.ATMEL_DFU
                Dim connected_bl_mode = FCUSB_IF.GetResourceString("connected_bl_mode", "Connected to FlashcatUSB in bootloader mode")
                PrintConsoleAndStatus(connected_bl_mode)
                FcFw.AVR_Update() 'Programs the current AVR firmware into ATMEL device
                Exit Sub
            Case FCUSB_BOARD.Classic
                PrintConsole(String.Format(connected_fw_ver, {"FlashcatUSB Classic", fw_str}))
                If Not FcFw.FirmwareCheck(CLASSIC_FW) Then Exit Sub
                Print_PCB_Version(usb_dev)
            Case FCUSB_BOARD.XPORT_PCB2
                PrintConsole(String.Format(connected_fw_ver, {"FlashcatUSB XPORT", fw_str}))
                If Not FcFw.FirmwareCheck(XPORT_PCB2_FW) Then Exit Sub
                Print_PCB_Version(usb_dev)
            Case FCUSB_BOARD.Professional_PCB5
                If usb_dev.BOOTLOADER() Then
                    Dim Logic As New FlashcatLogic(FCUSB_IF, usb_dev)
                    Logic.Bootloader_UpdateFirmware("PCB5_Source.bin") : Exit Sub
                End If
                PrintConsole(String.Format(connected_fw_ver, {"FlashcatUSB Pro (PCB 5.x)", fw_str}))
                If Not FcFw.FirmwareCheck(PRO_PCB5_FW) Then Exit Sub
            Case FCUSB_BOARD.Mach1 'Designed for high-density/high-speed devices (such as 1Gbit+ NOR/MLC NAND)
                If usb_dev.BOOTLOADER() Then
                    Dim Logic As New FlashcatLogic(FCUSB_IF, usb_dev)
                    Logic.Bootloader_UpdateFirmware("Mach1_v2_Source.bin") : Exit Sub
                End If
                PrintConsole(String.Format(connected_fw_ver, {"FlashcatUSB Mach¹", fw_str}))
                If Not FcFw.FirmwareCheck(MACH1_PCB2_FW) Then Exit Sub
            Case FCUSB_BOARD.NotSupported
                PrintConsoleAndStatus("Hardware version is no longer supported")
                Exit Sub
        End Select
        Dim SupportedModes() As DeviceMode = GetSupportedModes(usb_dev)
        If SupportedModes IsNot Nothing AndAlso SupportedModes.Length > 0 Then
            If (Array.IndexOf(SupportedModes, FCUSB_IF.MySettings.OPERATION_MODE) = -1) Then
                If usb_dev.HWBOARD = FCUSB_BOARD.Mach1 Then
                    FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND
                Else
                    FCUSB_IF.MySettings.OPERATION_MODE = SupportedModes(0)
                End If
            End If
        End If
        Select Case usb_dev.HWBOARD
            Case FCUSB_BOARD.Professional_PCB5
                Dim Logic As New FlashcatLogic(FCUSB_IF, usb_dev)
                If Not Logic.FCUSBPRO_LoadBitstream(FCUSB_IF.MySettings.VOLT_SELECT) Then
                    PrintConsoleAndStatus("Error: unable to load FPGA bitstream")
                    Exit Sub
                End If
                If Not Logic.SMC_Integrity_Check(usb_dev) Then
                    PrintConsoleAndStatus("Error: SMC failed integrity check")
                    Exit Sub
                End If
            Case FCUSB_BOARD.Mach1
                Dim Logic As New FlashcatLogic(FCUSB_IF, usb_dev)
                If Not Logic.MACH1_Init(FCUSB_IF.MySettings.VOLT_SELECT) Then Exit Sub
                If Not Logic.SMC_Integrity_Check(usb_dev) Then
                    PrintConsoleAndStatus("Error: SMC failed integrity check")
                    Exit Sub
                End If
        End Select
        'GUI?.USBDeviceConnected(usb_dev)
        MyConsole.FCUSB_USB = usb_dev
        MyConsole.device_connected = True
    End Sub

    Private Sub OnUsbDevice_Disconnected(usb_dev As FCUSB_DEVICE) Handles USBCLIENT.DeviceDisconnected
        If Not FCUSB_IF.RemoveDevice(usb_dev) Then Exit Sub
        Dim fcusb_hardware As String
        If (usb_dev.HWBOARD = FCUSB_BOARD.Professional_PCB5) Then
            fcusb_hardware = "FlashcatUSB Pro"
        ElseIf usb_dev.HWBOARD = FCUSB_BOARD.Mach1 Then
            fcusb_hardware = "FlashcatUSB Mach¹"
        ElseIf usb_dev.HWBOARD = FCUSB_BOARD.XPORT_PCB2 Then
            fcusb_hardware = "FlashcatUSB XPORT"
        Else
            fcusb_hardware = "FlashcatUSB Classic"
        End If
        Dim disconnected_from_device = FCUSB_IF.GetResourceString("disconnected_from_device", "Disconnected from {0} device")
        PrintConsoleAndStatus(String.Format(disconnected_from_device, fcusb_hardware))
        'GUI?.USBDeviceDisconnected(usb_dev)
    End Sub
    'Called whent the device is closing
    Public Sub AppClosing()
        FCUSB_IF.MEM_IF.AbortOperations()
        'GUI?.MyTabs_RemoveAll()
        USBCLIENT.DisconnectAll()
        USBCLIENT.CloseService = True 'This will call disconnect all devices
        FCUSB_IF.ClosingTime = True 'Do this last
        Utilities.Sleep(200)
        FCUSB_IF.MySettings.Save()
    End Sub

    Public Function Connected_Event(PRG_IF As MemoryDeviceUSB, block_size As Integer, Optional access As FlashAccess = FlashAccess.ReadWriteErase) As MemoryDeviceInstance
        Try
            Utilities.Sleep(150) 'Some devices (such as Spansion 128mbit devices) need a delay here
            Dim dev_inst As MemoryDeviceInstance = FCUSB_IF.MEM_IF.Add(PRG_IF, access)
            AddHandler dev_inst.PrintConsole, AddressOf PrintConsole
            AddHandler dev_inst.SetStatus, AddressOf SetStatus
            AddHandler dev_inst.WriteOperationSucceded, AddressOf IF_WriteSuccessful
            AddHandler dev_inst.WriteOperationFailed, AddressOf IF_WriteFailed
            dev_inst.PreferredBlockSize = block_size
            dev_inst.RetryWriteCount = FCUSB_IF.MySettings.RETRY_WRITE_ATTEMPTS
            dev_inst.NAND_SkipBadBlock = FCUSB_IF.MySettings.NAND_SkipBadBlock
            dev_inst.BinarySwap = New Utilities.BitSwap(FCUSB_IF.MySettings.BIT_ENDIAN, FCUSB_IF.MySettings.BIT_SWAP)
            'GUI?.OnNewDeviceConnected(dev_inst)
            Return dev_inst
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

#End Region

#Region "Events"

    Public Sub FCUSB_PrintConsoleEvent(msg As String) Handles FCUSB_IF.PrintConsoleEvent
        PrintConsole(msg)
    End Sub

    Public Sub FCUSB_SetStatusEvent(msg As String) Handles FCUSB_IF.SetStatusEvent
        SetStatus(msg)
    End Sub

    Public Sub FCUSB_SetProgressEvent(percent As Integer) Handles FCUSB_IF.SetProgressEvent
        If (percent = -2) Then 'Create progress bar
            MyConsole.Progress_Create()
            SetProgress(0)
        ElseIf (percent = -1) Then 'Dispose of progress bar
            ProgressBar_Dispose()
        Else
            SetProgress(percent)
        End If
    End Sub

    Public Sub FCUSB_ExecuteScript(script_lines() As String) Handles FCUSB_IF.ExecuteScript
        ScriptProcessor.RunScript(script_lines)
    End Sub

    Public Sub FCUSB_DetectEvent_Connected(PRG_IF As MemoryDeviceUSB, block_size As Integer, access As FlashAccess) Handles FCUSB_IF.DetectEvent_Connected
        Connected_Event(PRG_IF, block_size, access)
    End Sub

    Private Sub IF_WriteSuccessful(mydev As MemoryDeviceInstance, x_oper As XFER_Operation)
        'GUI?.SuccessfulWriteOperation(mydev, x_oper)
    End Sub

    Private Sub IF_WriteFailed(mydev As MemoryDeviceInstance, Params As WriteParameters, ByRef ContinueOperation As Boolean)
        Dim mem_verify_failed_at = FCUSB_IF.GetResourceString("mem_verify_failed_at", "Data verification failed at 0x{0}")
        PrintConsole(String.Format(mem_verify_failed_at, Hex(Params.Address).PadLeft(8, "0"c)))
        ContinueOperation = False 'Stop console operation
    End Sub

#End Region

#Region "Shell User Interface"

    Public Function PromptUser_OpenFile(Optional title As String = "Choose file to open", Optional filter As String = "All files (*.*)|*.*", Optional opt_path As String = "\") As String
        Return MyConsole.Console_Ask(title)
    End Function

    Public Function PromptUser_SaveFile(Optional title As String = "Choose location to save", Optional filter As String = "All files (*.*)|*.*", Optional default_file As String = "") As String
        Return MyConsole.Console_Ask(title)
    End Function

    Public Function PromptUser_Ask(the_question As String) As Boolean
        Dim response As String = MyConsole.Console_Ask(the_question)
        Return response.ToUpper().Equals("YES")
    End Function

    Public Sub PromptUser_Msg(message_txt As String) Handles ScriptProcessor.PromptUser_Msg
        MsgBox(message_txt, MsgBoxStyle.Information, "FlashcatUSB")
    End Sub

    Public Sub SetProgress(percent As Integer)
        MyConsole.Progress_Set(0, percent)
    End Sub

    Public Sub ProgressBar_Dispose()
        'ProgressBar_Percent(0)
        'MemDevSelected = Nothing
        MyConsole.Progress_Remove()
    End Sub

    Private Sub ScriptProcessor_PrintConsole(msg As String) Handles ScriptProcessor.PrintConsole
        PrintConsole(msg)
    End Sub

    Private Sub ScriptProcessor_SetStatus(msg As String) Handles ScriptProcessor.SetStatus
        SetStatus(msg)
    End Sub

    Private Sub ScriptProcessor_PromptUser_Ask(question As String, ByRef response As Boolean) Handles ScriptProcessor.PromptUser_Ask
        response = PromptUser_Ask(question)
    End Sub

#End Region

    Public Function GetDeviceParams() As DetectParams
        Dim my_params As New DetectParams
        my_params.SPI_USER = FCUSB_IF.MySettings.SPI_USER
        my_params.SPI_CLOCK = MyConsole.MyOperation.SPI_FREQ
        my_params.SQI_CLOCK = MyConsole.MyOperation.SQI_FREQ
        my_params.SPI_EEPROM = MyConsole.MyOperation.SPI_EEPROM
        my_params.PARALLEL_EEPROM = MyConsole.MyOperation.PARALLEL_EEPROM
        my_params.I2C_INDEX = MyConsole.MyOperation.I2C_EEPROM
        my_params.I2C_SPEED = I2C_SPEED_MODE._400kHz
        my_params.I2C_MEM_ADDRESS = &HA0
        my_params.I2C_DEV_ADDRESS = &HAA
        my_params.NOR_READ_ACCESS = FCUSB_IF.MySettings.NOR_READ_ACCESS
        my_params.NOR_WE_PULSE = FCUSB_IF.MySettings.NOR_WE_PULSE
        my_params.NAND_Layout = FCUSB_IF.MySettings.NAND_Layout
        Return my_params
    End Function

    Private Sub Print_PCB_Version(usb_dev As FCUSB_DEVICE)
        Dim eeprom(5) As Byte
        usb_dev.USB_CONTROL_MSG_IN(USBREQ.EEPROM_RD, eeprom, (CUInt(6) << 16))
        If (eeprom(0) = 255) Then
            PrintConsole(String.Format("Hardware version: {0}", "not programmed"))
        Else
            Dim pcb_version As String = Utilities.Bytes.ToChrString(eeprom)
            PrintConsole(String.Format("Hardware version: {0}", pcb_version))
        End If
    End Sub

End Module