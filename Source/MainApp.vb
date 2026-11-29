'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Option Strict On

Imports System.Threading
Imports FlashcatUSB.ECC_LIB
Imports FlashcatUSB.FcDetectDevice
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.FlashcatFwLogic
Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.USB
Imports FlashcatUSB.MemControl

Public Module MainApp
    Public MyLocation As String
    Public WithEvents ScriptProcessor As New EC_ScriptEngine.Processor
    Public WithEvents ScriptExt As ScriptExtension
    Public WithEvents USBCLIENT As HostClient
    Public WithEvents FCUSB_IF As New FlashcatInterface

    Public Platform As String

    Public Const IS_DEBUG_VER As Boolean = False 'CHANGE THIS!!!
    Public GUI As MainForm
    Private FcMutex As Mutex
    Public Property DefaultLocation As String = Application.StartupPath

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
        My.Application.ChangeUICulture("en-US")
        My.Application.ChangeCulture("en-US")
        If args.Length = 2 AndAlso args(0).ToUpper.StartsWith("-PATH") Then
            Dim n As New IO.DirectoryInfo(args(1))
            If n.Exists Then DefaultLocation = n.FullName.ToString
        End If

        ECC_CheckForLibrary()

        'CUSTOM_SPI_DEV = New SPI_NOR("User-defined", VCC_IF.SERIAL_3V, 1048576, 0, 0)
        Thread.CurrentThread.Name = "rootApp"
        Platform = Environment.OSVersion.Platform & " (" & Utilities.GetOsBitsString() & ")"

        FCUSB_IF.MyResourceManager = My.Resources.english.ResourceManager
        FCUSB_IF.MySettings = New FlashcatSettings(SettingsMode.FromRegistry)
        FCUSB_IF.MyDatabase = New FlashDatabase

        LoadLanguageSetting()

        Dim licensed_to = FCUSB_IF.MySettings.LICENSED_TO
        Dim exp = FCUSB_IF.MySettings.LICENSE_EXP
        Dim key = FCUSB_IF.MySettings.LICENSE_KEY
        Dim crc = FCUSB_IF.MySettings.LICENSE_CRC
        LicenseSystem_Init(key, licensed_to, exp, crc)

        ScriptExt = New ScriptExtension(ScriptProcessor, FCUSB_IF)
        ScriptGUI.AddInternalMethods()
        Validate_EEPROM_Selections()

        GUI = New MainForm
        USBCLIENT = New HostClient(IS_DEBUG_VER)
        USBCLIENT.StartService()
        Application.Run(GUI)
        AppClosing()
    End Sub

    Private Sub Validate_EEPROM_Selections()
        Try
            Dim EEPROM_FOUND As Boolean = False
            If Not FCUSB_IF.MySettings.SPI_EEPROM.Equals("") Then
                Dim d() As SPI_NOR = FCUSB_IF.MyDatabase.GetDevices_SERIAL_EEPROM()
                For Each dev In d
                    If dev.NAME.Equals(FCUSB_IF.MySettings.SPI_EEPROM) Then
                        EEPROM_FOUND = True
                        Exit For
                    End If
                Next
            End If
            If Not EEPROM_FOUND Then FCUSB_IF.MySettings.SPI_EEPROM = ""
        Catch ex As Exception
            FCUSB_IF.MySettings.SPI_EEPROM = ""
        End Try
        Try
            Dim EEPROM_FOUND As Boolean = False
            If Not FCUSB_IF.MySettings.PARALLEL_EEPROM.Equals("") Then
                Dim d() As P_NOR = FCUSB_IF.MyDatabase.GetDevices_PARALLEL_EEPROM()
                For Each dev In d
                    If dev.NAME.Equals(FCUSB_IF.MySettings.PARALLEL_EEPROM) Then
                        EEPROM_FOUND = True
                        Exit For
                    End If
                Next
            End If
            If Not EEPROM_FOUND Then FCUSB_IF.MySettings.PARALLEL_EEPROM = ""
        Catch ex As Exception
            FCUSB_IF.MySettings.PARALLEL_EEPROM = ""
        End Try
    End Sub

    Public Sub PrintConsole(message As String)
        If FCUSB_IF.ClosingTime Then Exit Sub
        GUI.PrintConsole(message)
    End Sub

    Public Sub SetStatus(message As String)
        GUI.SetStatus(message)
    End Sub

    Public Sub PrintConsoleAndStatus(message As String)
        If FCUSB_IF.ClosingTime Then Exit Sub
        GUI.PrintConsole(message)
        GUI.SetStatus(message)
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

#Region "USB CONNECTED EVENTS"
    'Called when the device connects to USB
    Private Sub OnUsbDevice_Connected(usb_dev As FCUSB_DEVICE) Handles USBCLIENT.DeviceConnected
        If FCUSB_IF.ClosingTime Then Exit Sub
        If Not FCUSB_IF.AddDevice(usb_dev, False) Then Exit Sub
        GUI?.SetConnectionStatus()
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
        GUI?.USBDeviceConnected(usb_dev)
    End Sub

    Private Sub OnUsbDevice_Disconnected(usb_dev As FCUSB_DEVICE) Handles USBCLIENT.DeviceDisconnected
        If Not FCUSB_IF.RemoveDevice(usb_dev) Then Exit Sub
        ECC_Dispose()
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
        GUI?.SetConnectionStatus()
    End Sub
    'Called whent the device is closing
    Public Sub AppClosing()
        FCUSB_IF.MEM_IF.AbortOperations()
        GUI?.MyTabs_RemoveAll()
        USBCLIENT.DisconnectAll()
        USBCLIENT.CloseService = True 'This will call disconnect all devices
        FCUSB_IF.ClosingTime = True 'Do this last
        Utilities.Sleep(200)
        FCUSB_IF.MySettings.Save()
    End Sub

    Public Function Connected_Event(PRG_IF As MemoryDeviceUSB, perferred_size As Integer, Optional access As FlashAccess = FlashAccess.ReadWriteErase) As MemoryDeviceInstance
        Try
            Utilities.Sleep(150) 'Some devices (such as Spansion 128mbit devices) need a delay here
            Dim dev_inst As MemoryDeviceInstance = FCUSB_IF.MEM_IF.Add(PRG_IF, access)
            AddHandler dev_inst.PrintConsole, AddressOf PrintConsole
            AddHandler dev_inst.SetStatus, AddressOf SetStatus
            AddHandler dev_inst.WriteOperationSucceded, AddressOf IF_WriteSuccessful
            AddHandler dev_inst.WriteOperationFailed, AddressOf IF_WriteFailed
            dev_inst.PreferredBlockSize = perferred_size
            dev_inst.RetryWriteCount = FCUSB_IF.MySettings.RETRY_WRITE_ATTEMPTS
            dev_inst.NAND_SkipBadBlock = FCUSB_IF.MySettings.NAND_SkipBadBlock
            dev_inst.BinarySwap = New Utilities.BitSwap(FCUSB_IF.MySettings.BIT_ENDIAN, FCUSB_IF.MySettings.BIT_SWAP)
            GUI?.OnNewDeviceConnected(dev_inst)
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
        SetProgress(percent)
    End Sub

    Public Sub FCUSB_ExecuteScript(script_lines() As String) Handles FCUSB_IF.ExecuteScript
        ScriptProcessor.RunScript(script_lines)
    End Sub

    Public Sub FCUSB_DetectEvent_Connected(PRG_IF As MemoryDeviceUSB, block_size As Integer, access As FlashAccess) Handles FCUSB_IF.DetectEvent_Connected
        Connected_Event(PRG_IF, block_size, access)
    End Sub

    Public Sub FCUSB_DetectEvent_Peripheral(PRG_IF As MemoryDeviceUSB, PERPH As FC_Peripheral) Handles FCUSB_IF.DetectEvent_Peripheral
        If PERPH = FC_Peripheral.Skyworks_Si514 Then
            GUI?.OnNewSkyworks(CType(PRG_IF, I2C_Programmer))
        ElseIf PERPH = FC_Peripheral.CPLD_ATF750C Then
            GUI?.OnNewATF750C(CType(PRG_IF, GAL_Programmer))
        End If
    End Sub

    Private Sub IF_WriteSuccessful(mydev As MemoryDeviceInstance, x_oper As XFER_Operation)
        GUI?.SuccessfulWriteOperation(mydev, x_oper)
    End Sub

    Private Sub IF_WriteFailed(mydev As MemoryDeviceInstance, Params As WriteParameters, ByRef ContinueOperation As Boolean)
        Dim mem_verify_failed_at = FCUSB_IF.GetResourceString("mem_verify_failed_at", "Data verification failed at 0x{0}")
        Dim mem_ask_continue = FCUSB_IF.GetResourceString("mem_ask_continue", "Continue write operation?")
        Dim mem_verify_failed_title = FCUSB_IF.GetResourceString("mem_verify_failed_title", "Error verification failed")
        Dim TitleTxt As String = String.Format(mem_verify_failed_at, Hex(Params.Address).PadLeft(8, "0"c))
        TitleTxt &= vbCrLf & vbCrLf & mem_ask_continue
        If MsgBox(TitleTxt, MsgBoxStyle.YesNo, mem_verify_failed_title) = MsgBoxResult.No Then
            ContinueOperation = False 'Stop operation
        Else
            ContinueOperation = True
        End If
    End Sub

#End Region

#Region "Script Support"
    Private ScriptBar As ProgressBar = Nothing
    Private Delegate Sub cbProgressBarPercent(percent As Integer)
    Private Delegate Sub cbProgressBarDispose()
    Private MemDevSelected As MemoryDeviceInstance

    Private Sub ScriptProcessor_PrintConsole(msg As String) Handles ScriptProcessor.PrintConsole
        PrintConsole(msg)
    End Sub

    Private Sub ScriptProcessor_SetStatus(msg As String) Handles ScriptProcessor.SetStatus
        SetStatus(msg)
    End Sub

    Private Sub ScriptProcessor_PromptUser_Msg(message_txt As String) Handles ScriptProcessor.PromptUser_Msg
        MsgBox(message_txt, MsgBoxStyle.Information, "FlashcatUSB")
    End Sub

    Private Sub ScriptProcessor_PromptUser_Ask(question As String, ByRef response As Boolean) Handles ScriptProcessor.PromptUser_Ask
        If MsgBox(question, MsgBoxStyle.YesNo, "FlashcatUSB") = MsgBoxResult.Yes Then
            response = True
        Else
            response = False
        End If
    End Sub

    Private Sub ScriptProcessor_PromptUser_OpenFile(title As String, filter As String, path As String, ByRef response As String) Handles ScriptProcessor.PromptUser_OpenFile
        Dim fileio_diagbox As New OpenFileDialog
        fileio_diagbox.CheckFileExists = True
        fileio_diagbox.Title = title
        fileio_diagbox.Filter = filter
        fileio_diagbox.InitialDirectory = DefaultLocation & path
        If (fileio_diagbox.ShowDialog = DialogResult.OK) Then
            response = fileio_diagbox.FileName
        Else
            response = String.Empty
        End If
    End Sub

    Private Sub ScriptProcessor_PromptUser_SaveFile(prompt_text As String, filter As String, default_file As String, ByRef response As String) Handles ScriptProcessor.PromptUser_SaveFile
        Dim fileio_diagbox As New SaveFileDialog
        fileio_diagbox.Filter = filter
        fileio_diagbox.Title = prompt_text
        fileio_diagbox.FileName = default_file
        fileio_diagbox.InitialDirectory = DefaultLocation
        If fileio_diagbox.ShowDialog = DialogResult.OK Then
            response = fileio_diagbox.FileName
        Else
            response = String.Empty
        End If
    End Sub

    Public Sub SetProgress(percent As Integer)
        Static LastPercent As Integer = -1
        If LastPercent = percent Then Exit Sub
        GUI?.SetStatusPageProgress(percent)
    End Sub
    'Adds a GUI Progress Bar to a user tab
    Public Sub ProgressBar_Add(index As Integer, bar_left As Integer, bar_top As Integer, bar_width As Integer)
        If GUI IsNot Nothing Then
            If GUI.Controls.Contains(ScriptBar) Then GUI.Controls.Remove(ScriptBar)
            ScriptBar = New ProgressBar
            ScriptBar.Name = "ScriptProgressBar"
            ScriptBar.Left = bar_left
            ScriptBar.Top = bar_top
            ScriptBar.Width = bar_width
            ScriptBar.Height = 12
            GUI.AddControlToTable(index, ScriptBar)
        End If
    End Sub

    Public Sub ProgressBar_SetDevice(mem_dev As MemoryDeviceInstance)
        MemDevSelected = mem_dev
    End Sub

    Public Sub ProgressBar_Percent(percent As Integer)
        If ScriptBar Is Nothing AndAlso MemDevSelected IsNot Nothing Then
            GUI?.SetProgress(MemDevSelected, percent)
        ElseIf ScriptBar IsNot Nothing Then
            If ScriptBar.InvokeRequired Then
                Dim n As New cbProgressBarPercent(AddressOf ProgressBar_Percent)
                ScriptBar.Invoke(n, {percent})
            Else
                ScriptBar.Value = percent
            End If
        End If
    End Sub

    Public Sub ProgressBar_Dispose()
        ProgressBar_Percent(0)
        MemDevSelected = Nothing
        If ScriptBar Is Nothing Then Exit Sub
        If ScriptBar.InvokeRequired Then
            Dim n As New cbProgressBarDispose(AddressOf ProgressBar_Dispose)
            ScriptBar.Invoke(n)
        Else
            ScriptBar.Dispose()
            ScriptBar = Nothing
        End If
    End Sub

#End Region

    Public Function GetDeviceParams() As DetectParams
        Dim my_params As DetectParams
        my_params.SPI_USER = FCUSB_IF.MySettings.SPI_USER
        my_params.SPI_CLOCK = FCUSB_IF.MySettings.SPI_CLOCK_MAX
        my_params.SQI_CLOCK = FCUSB_IF.MySettings.SQI_CLOCK_MAX
        my_params.SPI_EEPROM = FCUSB_IF.MySettings.SPI_EEPROM
        my_params.PARALLEL_EEPROM = FCUSB_IF.MySettings.PARALLEL_EEPROM
        my_params.I2C_INDEX = FCUSB_IF.MySettings.I2C_INDEX
        my_params.I2C_SPEED = FCUSB_IF.MySettings.I2C_SPEED
        my_params.I2C_MEM_ADDRESS = FCUSB_IF.MySettings.I2C_MEM_ADDRESS
        my_params.I2C_DEV_ADDRESS = FCUSB_IF.MySettings.I2C_DEV_ADDRESS
        my_params.NOR_READ_ACCESS = FCUSB_IF.MySettings.NOR_READ_ACCESS
        my_params.NOR_WE_PULSE = FCUSB_IF.MySettings.NOR_WE_PULSE
        my_params.NAND_Layout = FCUSB_IF.MySettings.NAND_Layout
        Return my_params
    End Function

    Public Sub ECC_Dispose()
        If NAND_ECC_CFG Is Nothing OrElse (Not FCUSB_IF.MySettings.ECC_FEATURE_ENABLED) Then Exit Sub
        Dim n_dev() As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevices()
        If n_dev Is Nothing OrElse n_dev.Length = 0 Then Exit Sub
        For Each mem_dev In n_dev
            If mem_dev.PRG_IF.GetType() Is GetType(PNAND_Programmer) Then
                Dim PNAND_IF = CType(mem_dev.PRG_IF, PNAND_Programmer)
                If PNAND_IF.ECC_ENG IsNot Nothing Then
                    PNAND_IF.ECC_ENG.Close()
                End If
            ElseIf mem_dev.GetType() Is GetType(SPINAND_Programmer) Then
                Dim SNAND_IF = CType(mem_dev.PRG_IF, SPINAND_Programmer)
                If SNAND_IF.ECC_ENG IsNot Nothing Then
                    SNAND_IF.ECC_ENG.Close()
                End If
            End If
        Next
    End Sub

    Private Sub Print_PCB_Version(usb_dev As FCUSB_DEVICE)

        'If (usb_dev.HW_VERSION.Equals(0.0F) OrElse usb_dev.HW_VERSION.Equals(255.0F)) Then
        '    Dim cmd = "Load.EEPROM(String.ToData(""PCB2.4""))"
        '    ScriptProcessor.ExecuteCommand(cmd)
        '    Exit Sub
        'End If

        If (usb_dev.HW_VERSION.Equals(0.0F)) Then
            PrintConsole(String.Format("Hardware version: {0}", "not programmed"))
        Else
            PrintConsole(String.Format("Hardware version: {0}", usb_dev.HW_VERSION.ToString()))
        End If
    End Sub

End Module