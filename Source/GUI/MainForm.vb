Imports System.ComponentModel
Imports System.IO.Compression
Imports System.Resources
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.FlashcatFwLogic
Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.USB
Imports FlashcatUSB.MemControl
Imports System.Collections.Concurrent

Public Class MainForm
    Private RM As ResourceManager = FCUSB_IF.MyResourceManager
    Private FCUSB As FCUSB_DEVICE = Nothing

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        GUI = Me
        Me.MinimumSize = Me.Size
        Me.MaximumSize = New Size(Me.Size.Width * 2, Me.Size.Height * 2)
        Me.MyTabs.DrawMode = TabDrawMode.OwnerDrawFixed
        Language_Setup()
        InitStatusMessage()
        'LoadSettingsIntoGui()
        ModeMenuItem_Setup()
        Dim os_ver As String = Utilities.PlatformIDToStr(Environment.OSVersion.Platform)
        PrintConsole(RM.GetString("welcome_to_flashcatusb") & ", build: " & FC_BUILD)
        PrintConsole("Copyright " & Date.Now.Year & " - Embedded Computers LLC")
        PrintConsole("Running on: " & os_ver & " (" & Utilities.GetOsBitsString() & ")")
        PrintConsole("FlashcatUSB Script Engine build: " & EC_ScriptEngine.Processor.Build)
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "EMMC Flash memory", FCUSB_IF.MyDatabase.PartCount(MemoryType.EMMC)))
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "Serial NOR memory", FCUSB_IF.MyDatabase.PartCount(MemoryType.SERIAL_NOR)))
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "Serial NAND", FCUSB_IF.MyDatabase.PartCount(MemoryType.SERIAL_NAND)))
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "Parallel NOR memory", FCUSB_IF.MyDatabase.PartCount(MemoryType.PARALLEL_NOR)))
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "Parallel NAND memory", FCUSB_IF.MyDatabase.PartCount(MemoryType.PARALLEL_NAND)))
        PrintConsole(String.Format(RM.GetString("gui_database_supported"), "OTP/UV EPROM memory", FCUSB_IF.MyDatabase.PartCount(MemoryType.OTP_EPROM)))
        statuspage_progress.Visible = False
        MyForm_LicenseInit()
        'mi_mode_emmc.Visible = False
        mi_jtag_menu.Visible = False
        Me.MyTabs.TabPages.Remove(TabDiag)
        If (Not ECC_LIB.ECC_DLL_Loaded) Then
            PrintConsole("WARNING: ECC.dll failed to load properly")
        End If
    End Sub


#Region "Diag"
    Private DIAG_IF As PARALLEL_NOR

    Private Sub cmdDiagInit_Click(sender As Object, e As EventArgs) Handles cmdDiagInit.Click
        Dim MyDevice = FCUSB_IF.GetDevice(0)
        DIAG_IF = New PARALLEL_NOR(FCUSB_IF, MyDevice)
        cbPin1.Checked = False
        cbPin2.Checked = False
        cbPin4.Checked = False
        cbPin5.Checked = False
        cbPin6.Checked = False
        cbPin7.Checked = False
        cbPin8.Checked = False
        cbPin10.Checked = False
        cbPin11.Checked = False
        cbPin13.Checked = False
        DIAG_IF.Diag_Init()
    End Sub

    Private Sub cmdDiagTest_Click(sender As Object, e As EventArgs) Handles cmdDiagTest.Click
        DIAG_IF.Diag_Test()
    End Sub

    Private Sub cbPin1_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin1.CheckedChanged
        DIAG_IF.Diag_SetPin(1, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin2_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin2.CheckedChanged
        DIAG_IF.Diag_SetPin(2, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin4_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin4.CheckedChanged
        DIAG_IF.Diag_SetPin(3, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin5_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin5.CheckedChanged
        DIAG_IF.Diag_SetPin(4, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin6_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin6.CheckedChanged
        DIAG_IF.Diag_SetPin(5, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin7_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin7.CheckedChanged
        DIAG_IF.Diag_SetPin(6, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin8_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin8.CheckedChanged
        DIAG_IF.Diag_SetPin(7, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin10_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin10.CheckedChanged
        DIAG_IF.Diag_SetPin(8, DirectCast(sender, CheckBox).Checked)
    End Sub

    Private Sub cbPin11_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin11.CheckedChanged
        DIAG_IF.Diag_SetPin(9, DirectCast(sender, CheckBox).Checked)
    End Sub
    Private Sub cbPin13_CheckedChanged(sender As Object, e As EventArgs) Handles cbPin13.CheckedChanged
        DIAG_IF.Diag_SetPin(10, DirectCast(sender, CheckBox).Checked)
    End Sub


#End Region

#Region "Language"

    Private Sub Language_Setup()
        Me.mi_main_menu.Text = RM.GetString("gui_menu_main")
        Me.mi_mode_menu.Text = RM.GetString("gui_menu_mode")
        Me.mi_script_menu.Text = RM.GetString("gui_menu_script")
        Me.mi_tools_menu.Text = RM.GetString("gui_menu_tools")
        Me.mi_Language.Text = RM.GetString("gui_menu_language")
        Me.mi_detect.Text = RM.GetString("gui_menu_main_detect")
        Me.mi_repeat.Text = RM.GetString("gui_menu_main_repeat")
        Me.mi_refresh.Text = RM.GetString("gui_menu_main_refresh")
        Me.mi_exit.Text = RM.GetString("gui_menu_main_exit")
        Me.mi_mode_settings.Text = RM.GetString("gui_menu_mode_settings")
        Me.mi_verify.Text = RM.GetString("gui_menu_mode_verify")
        Me.mi_bit_swapping.Text = RM.GetString("gui_menu_mode_bitswap")
        Me.mi_endian.Text = RM.GetString("gui_menu_mode_endian")
        Me.mi_1V8.Text = String.Format(RM.GetString("gui_menu_mode_voltage"), "1.8v")
        Me.mi_3V3.Text = String.Format(RM.GetString("gui_menu_mode_voltage"), "3.3v")
        Me.mi_script_selected.Text = RM.GetString("gui_menu_script_select")
        Me.mi_script_load.Text = RM.GetString("gui_menu_script_load")
        Me.mi_script_unload.Text = RM.GetString("gui_menu_script_unload")
        Me.mi_erase_tool.Text = RM.GetString("gui_menu_tools_erase")
        Me.mi_create_img.Text = RM.GetString("gui_menu_tools_create")
        Me.mi_write_img.Text = RM.GetString("gui_menu_tools_write")
        Me.mi_nand_map.Text = RM.GetString("gui_menu_tools_mem_map")
        Me.mi_device_features.Text = RM.GetString("gui_menu_tools_vendor")
        Me.TabStatus.Text = "  " & RM.GetString("gui_tab_status") & "  "
        Me.TabConsole.Text = "  " & RM.GetString("gui_tab_console") & "  "
        Me.FlashStatusLabel.Text = RM.GetString("gui_status_welcome")
        Me.lblStatus.Text = RM.GetString("gui_fcusb_disconnected")
    End Sub

    Private Sub mi_language_english_Click(sender As Object, e As EventArgs) Handles mi_language_english.Click
        RM = My.Resources.english.ResourceManager : FCUSB_IF.MySettings.LanguageName = "English"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_spanish_Click(sender As Object, e As EventArgs) Handles mi_language_spanish.Click
        RM = My.Resources.spanish.ResourceManager : FCUSB_IF.MySettings.LanguageName = "Spanish"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_french_Click(sender As Object, e As EventArgs) Handles mi_language_french.Click
        RM = My.Resources.french.ResourceManager : FCUSB_IF.MySettings.LanguageName = "French"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_portuguese_Click(sender As Object, e As EventArgs) Handles mi_language_portuguese.Click
        RM = My.Resources.portuguese.ResourceManager : FCUSB_IF.MySettings.LanguageName = "Portuguese"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_russian_Click(sender As Object, e As EventArgs) Handles mi_language_russian.Click
        RM = My.Resources.russian.ResourceManager : FCUSB_IF.MySettings.LanguageName = "Russian"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_chinese_Click(sender As Object, e As EventArgs) Handles mi_language_chinese.Click
        RM = My.Resources.chinese.ResourceManager : FCUSB_IF.MySettings.LanguageName = "Chinese"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_language_italian_Click(sender As Object, e As EventArgs) Handles mi_language_italian.Click
        RM = My.Resources.italian.ResourceManager : FCUSB_IF.MySettings.LanguageName = "Italian"
        Language_Setup()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_langauge_german_Click(sender As Object, e As EventArgs) Handles mi_langauge_german.Click
        RM = My.Resources.german.ResourceManager : FCUSB_IF.MySettings.LanguageName = "German"
        Language_Setup()
        DetectDeviceEvent()
    End Sub


#End Region

#Region "Status System"
    Private StatusMessageControls() As Control 'Holds the label that the form displays

    Public Sub SetStatusPageProgress(percent As Integer)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() SetStatusPageProgress(percent))
        Else
            If (percent > 100) Then percent = 100
            Dim InProgress As Boolean = (Me.statuspage_progress.Value > 0)
            If (InProgress And percent = 0) Then
                Me.statuspage_progress.Value = 0
                Me.statuspage_progress.Visible = False
            Else
                Me.statuspage_progress.Value = percent
                Me.statuspage_progress.Visible = True
            End If
        End If
    End Sub

    Private Sub UpdateStatusMessage(Label As String, Msg As String)
        Try
            If Me.InvokeRequired Then
                Me.Invoke(Sub() UpdateStatusMessage(Label, Msg))
            Else
                For i = 0 To StatusMessageControls.Length - 1
                    Dim o As Object = DirectCast(StatusMessageControls(i), Label).Tag
                    If o IsNot Nothing AndAlso CStr(o).ToUpper = Label.ToUpper Then
                        DirectCast(StatusMessageControls(i), Label).Text = Label & ": " & Msg
                        Exit Sub
                    End If
                Next
                For i = 0 To StatusMessageControls.Length - 1
                    Dim o As Object = DirectCast(StatusMessageControls(i), Label).Tag
                    If o Is Nothing OrElse CStr(o) = "" Then
                        DirectCast(StatusMessageControls(i), Label).Tag = Label
                        DirectCast(StatusMessageControls(i), Label).Text = Label & ": " & Msg
                        Exit Sub
                    End If
                Next
                Me.Refresh()
                Application.DoEvents()
            End If
        Catch ex As Exception
        End Try
    End Sub

    Public Sub RemoveStatusMessage(Label As String)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() RemoveStatusMessage(Label))
        Else
            Dim LabelCollector As New ArrayList
            For i = 0 To StatusMessageControls.Length - 1
                Dim o As Object = DirectCast(StatusMessageControls(i), Label).Tag
                If o IsNot Nothing AndAlso Not CStr(o).ToUpper = Label.ToUpper Then
                    Dim n As New Label With {.Tag = StatusMessageControls(i).Tag, .Text = StatusMessageControls(i).Text}
                    LabelCollector.Add(n)
                End If
            Next
            ClearStatusMessage()
            For i = 0 To LabelCollector.Count - 1
                DirectCast(StatusMessageControls(i), Label).Tag = DirectCast(LabelCollector(i), Label).Tag
                DirectCast(StatusMessageControls(i), Label).Text = DirectCast(LabelCollector(i), Label).Text
            Next
        End If
    End Sub

    Public Sub RemoveStatusMessageStartsWith(Label As String)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() RemoveStatusMessageStartsWith(Label))
        Else
            Dim LabelCollector As New ArrayList
            For i = 0 To StatusMessageControls.Length - 1
                Dim o As Object = DirectCast(StatusMessageControls(i), Label).Tag
                If o IsNot Nothing AndAlso Not CStr(o).ToUpper.StartsWith(Label.ToUpper) Then
                    Dim n As New Label With {.Tag = StatusMessageControls(i).Tag, .Text = StatusMessageControls(i).Text}
                    LabelCollector.Add(n)
                End If
            Next
            ClearStatusMessage()
            For i = 0 To LabelCollector.Count - 1
                DirectCast(StatusMessageControls(i), Label).Tag = DirectCast(LabelCollector(i), Label).Tag
                DirectCast(StatusMessageControls(i), Label).Text = DirectCast(LabelCollector(i), Label).Text
                Application.DoEvents()
            Next
        End If
    End Sub

    'Removes all of the text of the status messages
    Public Sub ClearStatusMessage()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() ClearStatusMessage())
        Else
            For i = 0 To StatusMessageControls.Length - 1
                DirectCast(StatusMessageControls(i), Label).Text = ""
                DirectCast(StatusMessageControls(i), Label).Tag = Nothing
            Next
        End If
    End Sub

    Public Sub InitStatusMessage()
        ReDim StatusMessageControls(6)
        StatusMessageControls(0) = sm1
        StatusMessageControls(1) = sm2
        StatusMessageControls(2) = sm3
        StatusMessageControls(3) = sm4
        StatusMessageControls(4) = sm5
        StatusMessageControls(5) = sm6
        StatusMessageControls(6) = sm7
    End Sub
    'This refreshes all of the memory devices currently connected
    Private Sub StatusMessages_LoadMemoryDevices()
        RemoveStatusMessageStartsWith(RM.GetString("gui_memory_device"))
        Dim device_tuples() = MyTabs_GetDeviceTuples()
        If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
        MyTabs.Refresh()
        Dim counter As Integer = 1
        For Each mem_tuple In device_tuples
            Dim flash_desc As String = mem_tuple.mem_dev.Name & " (" & Format(mem_tuple.mem_dev.Size, "#,###") & " bytes)"
            UpdateStatusMessage(RM.GetString("gui_memory_device") & " " & counter, flash_desc)
        Next
    End Sub
#End Region

#Region "Console Tab"
    Private CommandThread As Threading.Thread
    Private ScriptCommand As String

    Public Sub PrintConsole(Msg As String)
        Try
            If FCUSB_IF.ClosingTime Then Exit Sub
            If Me.InvokeRequired Then
                Me.Invoke(Sub() PrintConsole(Msg))
            Else
                ConsoleBox.BeginUpdate()
                ConsoleBox.Items.Add(Msg)
                If ConsoleBox.Items.Count > 750 Then
                    For i = 0 To 249
                        ConsoleBox.Items.RemoveAt(0)
                    Next
                End If
                ConsoleBox.SelectedIndex = ConsoleBox.Items.Count - 1
                ConsoleBox.EndUpdate()
                Application.DoEvents()
            End If
        Catch ex As Exception
        End Try
    End Sub

    Private Sub cmdSaveLog_Click(sender As Object, e As EventArgs) Handles cmdSaveLog.Click
        If ConsoleBox.Items.Count = 0 Then Exit Sub
        Dim fDiag As New SaveFileDialog
        fDiag.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*"
        fDiag.Title = RM.GetString("gui_save_dialog")
        fDiag.FileName = "FCUSB.console.log.txt"
        If fDiag.ShowDialog = DialogResult.OK Then
            Dim logfile(ConsoleBox.Items.Count - 1) As String
            Dim i As Integer
            For i = 0 To logfile.Length - 1
                logfile(i) = ConsoleBox.Items.Item(i).ToString
            Next
            Try
                Utilities.FileIO.WriteFile(logfile, fDiag.FileName)
            Catch ex As Exception
            End Try
        End If
    End Sub

    Private Sub cmd_console_copy_Click(sender As Object, e As EventArgs) Handles cmd_console_copy.Click
        Try
            Dim clip_txt As String = ""
            For i = 0 To ConsoleBox.Items.Count - 1
                clip_txt &= ConsoleBox.Items.Item(i).ToString
                If i <> ConsoleBox.Items.Count - 1 Then
                    clip_txt &= vbCrLf
                End If
            Next
            My.Computer.Clipboard.SetText(clip_txt)
            SetStatus(RM.GetString("gui_console_text_copied"))
        Catch ex As Exception
        End Try
    End Sub

    Private Sub txtInput_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txtInput.KeyPress
        If (Asc(e.KeyChar) = 13) Then 'Enter key was pressed
            ScriptCommand = txtInput.Text
            txtInput.Text = ""
            Application.DoEvents()
            CommandThread = New Threading.Thread(AddressOf CmdThreadExec)
            CommandThread.IsBackground = True
            CommandThread.Name = "ScriptExecThread"
            CommandThread.SetApartmentState(Threading.ApartmentState.STA)
            CommandThread.Start()
        End If
    End Sub
    'This is so that the console command does not tie up the Form or input boxes etc
    Private Sub CmdThreadExec()
        Try
            ScriptProcessor.ExecuteCommand(ScriptCommand)
        Catch ex As Exception
        End Try
    End Sub

#End Region

#Region "Repeat Feature"
    Private MyLastOperation As XFER_Operation
    Private MyLastMemoryDevice As MemoryDeviceInstance = Nothing

    Public Sub SuccessfulWriteOperation(mem_dev As MemoryDeviceInstance, wr_oper As XFER_Operation)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() SuccessfulWriteOperation(mem_dev, wr_oper))
        Else
            MyLastMemoryDevice = mem_dev
            MyLastOperation = wr_oper
            mi_repeat.Enabled = True
        End If
    End Sub

    Private Sub miRepeatWrite_Click(sender As Object, e As EventArgs) Handles mi_repeat.Click
        Try
            mi_repeat.Enabled = False
            MainApp.PrintConsole(RM.GetString("gui_repeat_beginning"))
            Me.FCUSB.Disconnect()
            Utilities.Sleep(200)
            Dim counter As Integer = 0
            Do While (Not Me.FCUSB.IS_CONNECTED)
                If counter = 100 Then '10 seconds
                    MainApp.PrintConsole(RM.GetString("gui_repeat_failed_reconnect"))
                    Exit Sub
                End If
                Application.DoEvents()
                Utilities.Sleep(100)
                counter += 1
            Loop
            Utilities.Sleep(1000)
            counter = 0
            Do While FCUSB_IF.MEM_IF.DeviceCount = 0
                If counter = 50 Then '10 seconds
                    MainApp.PrintConsole(RM.GetString("gui_repeat_failed_detect"))
                    Exit Sub
                End If
                Application.DoEvents()
                Utilities.Sleep(100)
                counter += 1
            Loop
            Dim selected_mem = MyTabs_GetDeviceTab(MyLastMemoryDevice)
            If selected_mem.mem_dev Is Nothing Then Exit Sub
            selected_mem.mem_control.PerformWriteOperation(MyLastOperation)
        Catch ex As Exception
        Finally
            mi_repeat.Enabled = True
        End Try
    End Sub

#End Region

#Region "Tab System"
    Private UserTabCount As Integer = 0

    Public Function GetUserTabCount() As Integer
        Return UserTabCount
    End Function
    'Removes all device tabs and user tabs
    Public Sub MyTabs_RemoveAll()
        Try
            If Me.InvokeRequired Then
                Me.Invoke(Sub() MyTabs_RemoveAll())
            Else
                If FCUSB_IF.ClosingTime Then Exit Sub
                Dim list As New List(Of TabPage)
                For Each page As TabPage In MyTabs.Controls
                    If page Is TabStatus Then
                    ElseIf page Is TabConsole Then
                    Else
                        list.Add(page)
                    End If
                Next
                For i = 0 To list.Count - 1
                    MyTabs.Controls.Remove(CType(list(i), Control))
                Next
                UserTabCount = 0
            End If
        Catch ex As Exception
        End Try
    End Sub

    Private Function MyTabs_GetDeviceTab(WithThisInstance As MemoryDeviceInstance) As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor)
        If Me.InvokeRequired Then
            Return CType(Me.Invoke(Function() MyTabs_GetDeviceTab(WithThisInstance)), (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        Else
            For Each page As TabPage In MyTabs.Controls
                If page Is TabStatus Then
                ElseIf page Is TabConsole Then
                ElseIf TabContainsMemDevice(page) Then
                    Dim selected_mem = DirectCast(page.Tag, (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
                    If selected_mem.mem_dev Is WithThisInstance Then Return selected_mem
                End If
            Next
            Return Nothing
        End If
    End Function

    Private Function MyTabs_GetDeviceTuples() As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor)()
        Try
            Dim list_out As New List(Of (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
            For Each page As TabPage In MyTabs.Controls
                If page Is TabStatus Then
                ElseIf page Is TabConsole Then
                ElseIf TabContainsMemDevice(page) Then
                    list_out.Add(DirectCast(page.Tag, (MemoryDeviceInstance, MemControl_Editor)))
                End If
            Next
            Return list_out.ToArray()
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Function MyTabs_GetSelectedTuple() As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor)
        If Me.InvokeRequired Then
            Dim result = Me.Invoke(Function() MyTabs_GetSelectedTuple())
            Return DirectCast(result, (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        Else
            Dim o As Object = MyTabs.SelectedTab.Tag
            If o Is Nothing Then Return Nothing
            Return DirectCast(o, (MemoryDeviceInstance, MemControl_Editor))
        End If
    End Function

    Public Sub AddControlToTable(tab_index As Integer, obj As Control)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() AddControlToTable(tab_index, obj))
        Else
            Dim usertab As TabPage = MyTabs_GetUserTab(tab_index)
            If usertab Is Nothing Then Exit Sub
            Dim c As Control = CType(obj, Control)
            usertab.Controls.Add(c)
            c.BringToFront()
        End If
    End Sub

    Public Sub MyTabs_CreateUserTab(TabName As String)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_CreateUserTab(TabName))
        Else
            Dim newTab As New TabPage(TabName)
            newTab.Name = "IND:" & CStr(UserTabCount)
            Me.MyTabs.Controls.Add(newTab)
            UserTabCount += 1
        End If
    End Sub

    Public Function MyTabs_GetUserTab(page_index As Integer) As TabPage
        Dim MyObj As String = "IND:" & page_index.ToString()
        For Each page As TabPage In MyTabs.Controls
            If page.Name.Equals(MyObj) Then Return page
        Next
        Return Nothing
    End Function
    'Removes tabs created by the script
    Public Sub MyTabs_RemoveUserTabs()
        If Me.MyTabs.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_RemoveUserTabs())
        Else
            Dim list As New List(Of TabPage)
            For Each gui_tab_page As TabPage In MyTabs.Controls
                If gui_tab_page Is TabStatus Then
                ElseIf gui_tab_page Is TabConsole Then
                ElseIf gui_tab_page.Name.StartsWith("IND:") Then
                    list.Add(gui_tab_page)
                End If
            Next
            For i = 0 To list.Count - 1
                MyTabs.Controls.Remove(CType(list(i), Control))
            Next
            UserTabCount = 0
        End If
    End Sub

    Private Sub MyTabs_DrawItem(sender As Object, e As DrawItemEventArgs) Handles MyTabs.DrawItem
        Dim SelectedTab As TabPage = MyTabs.TabPages(e.Index) 'Select the active tab
        Dim HeaderRect As Rectangle = MyTabs.GetTabRect(e.Index) 'Get the area of the header of this TabPage
        Dim TextBrush As New SolidBrush(Color.Black) 'Create a Brush to paint the Text
        'Set the Alignment of the Text
        Dim sf As New StringFormat(StringFormatFlags.NoWrap)
        sf.Alignment = StringAlignment.Center
        sf.LineAlignment = StringAlignment.Center
        'Paint the Text using the appropriate Bold setting 
        If Convert.ToBoolean(e.State And DrawItemState.Selected) Then
            Dim BoldFont As New Font(MyTabs.Font.Name, MyTabs.Font.Size, FontStyle.Bold)
            e.Graphics.DrawString(SelectedTab.Text.Trim, BoldFont, TextBrush, HeaderRect, sf)
            Dim LineY As Integer = HeaderRect.Y + HeaderRect.Height 'This draws the line between the tab and the tab form
            e.Graphics.DrawLine(New Pen(Control.DefaultBackColor), HeaderRect.X, LineY, HeaderRect.X + HeaderRect.Width, LineY)
        Else
            e.Graphics.DrawString(SelectedTab.Text.Trim, e.Font, TextBrush, HeaderRect, sf)
        End If
        TextBrush.Dispose() 'Dispose of the Brush
    End Sub

    Public Sub MyTabs_RefreshAll()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_RefreshAll())
        Else
            Dim device_tuples() = MyTabs_GetDeviceTuples()
            If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
            For Each device_tuple In device_tuples
                device_tuple.mem_control.RefreshView()
            Next
        End If
    End Sub

    Public Sub MyTabs_DisabledControls(show_cancel_button As Boolean)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_DisabledControls(show_cancel_button))
        Else
            Dim device_tuples() = MyTabs_GetDeviceTuples()
            If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
            For Each device_tuple In device_tuples
                device_tuple.mem_control.DisableControls(show_cancel_button)
            Next
        End If
    End Sub

    Public Sub MyTabs_EnableControls()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_EnableControls())
        Else
            Dim device_tuples() = MyTabs_GetDeviceTuples()
            If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
            For Each device_tuple In device_tuples
                device_tuple.mem_control.EnableControls()
            Next
        End If
    End Sub

    Public Sub MyTabs_SetUserTabControlTxt(usertabind As Integer, UserControl As String, NewText As String)
        If Me.MyTabs.InvokeRequired Then
            Me.Invoke(Sub() MyTabs_SetUserTabControlTxt(usertabind, UserControl, NewText))
        Else
            Dim usertab As TabPage = MyTabs_GetUserTab(usertabind)
            If usertab Is Nothing Then Exit Sub
            For Each user_control As Control In usertab.Controls
                If user_control.Name.ToString.ToUpper.Equals(UserControl.ToUpper) Then
                    user_control.Text = NewText
                    If user_control.GetType Is GetType(TextBox) Then
                        Dim t As TextBox = CType(user_control, TextBox)
                        t.SelectionStart = 0
                    End If
                    Exit Sub
                End If
            Next
        End If
    End Sub

    Public Function MyTabs_GetUserTabControlText(usertabind As Integer, UserControl As String) As String
        If Me.MyTabs.InvokeRequired Then
            Return CStr(Me.Invoke(Function() MyTabs_GetUserTabControlText(usertabind, UserControl)))
        Else
            Dim usertab As TabPage = MyTabs_GetUserTab(usertabind)
            If usertab Is Nothing Then Return String.Empty
            For Each user_control As Control In usertab.Controls
                If user_control.Name.ToUpper.Equals(UserControl.ToUpper) Then
                    Return user_control.Text
                End If
            Next
            Return String.Empty
        End If
    End Function

    Public Function MyTabs_GetUserTabControl(ControlName As String, TabIndex As Integer) As String
        Dim MyObj As String = "IND:" & CStr(TabIndex)
        For Each page As TabPage In MyTabs.Controls
            If page.Name.Equals(MyObj) Then
                For Each Ct As Control In page.Controls
                    If Ct.Name.ToUpper.Equals(ControlName.ToUpper) Then
                        Return Ct.Text
                    End If
                Next
                Exit For
            End If
        Next
        Return String.Empty
    End Function

    Public Sub HandleButtons(usertabind As Integer, Enabled As Boolean, BtnName As String)
        Dim usertab As TabPage = MyTabs_GetUserTab(usertabind)
        If usertab Is Nothing Then Exit Sub
        For Each user_control As Control In usertab.Controls
            If user_control.GetType Is GetType(Button) Then
                If (user_control.Name.ToString.ToUpper() = BtnName.ToUpper()) Or BtnName.Equals("") Then
                    If Enabled Then
                        EnableButton(CType(user_control, Button))
                    Else
                        DisableButton(CType(user_control, Button))
                    End If
                End If
            End If
        Next
    End Sub

    Public Sub DisableButton(b As Button)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() DisableButton(b))
        Else
            b.Enabled = False
        End If
    End Sub

    Public Sub EnableButton(b As Button)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() EnableButton(b))
        Else
            b.Enabled = True
        End If
    End Sub

    Private Function TabContainsMemDevice(page As TabPage) As Boolean
        Try
            If page.Tag Is Nothing Then Return False
            Dim selected_mem = DirectCast(page.Tag, (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
            If selected_mem.mem_dev Is Nothing Then Return False
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

#End Region

#Region "Mode Menu"
    Private MyModeMenuItems As New List(Of ToolStripMenuItem)

    Private Sub ModeMenuItem_Setup()
        mi_mode_spi.Tag = DeviceMode.SPI
        AddHandler mi_mode_spi.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_spi)
        mi_mode_sqi.Tag = DeviceMode.SQI
        AddHandler mi_mode_sqi.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_sqi)
        mi_mode_spieeprom.Tag = DeviceMode.SPI_EEPROM
        AddHandler mi_mode_spieeprom.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_spieeprom)
        mi_mode_i2c.Tag = DeviceMode.I2C_EEPROM
        AddHandler mi_mode_i2c.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_i2c)
        mi_mode_pnor.Tag = DeviceMode.PNOR
        AddHandler mi_mode_pnor.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_pnor)
        mi_mode_pnand.Tag = DeviceMode.PNAND
        AddHandler mi_mode_pnand.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_pnand)
        mi_mode_fwh.Tag = DeviceMode.FWH
        AddHandler mi_mode_fwh.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_fwh)
        mi_mode_peeprom.Tag = DeviceMode.P_EEPROM
        AddHandler mi_mode_peeprom.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_peeprom)
        mi_mode_eprom_otp.Tag = DeviceMode.EPROM
        AddHandler mi_mode_eprom_otp.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_eprom_otp)
        mi_mode_spi_nand.Tag = DeviceMode.SPI_NAND
        AddHandler mi_mode_spi_nand.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_spi_nand)
        mi_mode_3wire.Tag = DeviceMode.Microwire
        AddHandler mi_mode_3wire.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_3wire)
        mi_mode_hyperflash.Tag = DeviceMode.HyperFlash
        AddHandler mi_mode_hyperflash.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_hyperflash)
        mi_mode_emmc.Tag = DeviceMode.EMMC
        AddHandler mi_mode_emmc.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_emmc)
        'Other menu
        mi_mode_1wire.Tag = DeviceMode.ONE_WIRE
        AddHandler mi_mode_1wire.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_1wire)
        mi_mode_atf750c.Tag = DeviceMode.ATF750C
        AddHandler mi_mode_atf750c.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_atf750c)
        mi_mode_raw.Tag = DeviceMode.PRAW
        AddHandler mi_mode_raw.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_raw)
        mi_mode_jtag.Tag = DeviceMode.JTAG
        AddHandler mi_mode_jtag.Click, AddressOf ModeMenuItem_OnClick
        MyModeMenuItems.Add(mi_mode_jtag)
    End Sub

    Private Sub ModeMenuItem_OnClick(sender As Object, e As EventArgs)
        Dim MenuItem = DirectCast(sender, ToolStripMenuItem)
        FCUSB_IF.MySettings.OPERATION_MODE = DirectCast(MenuItem.Tag, DeviceMode)
        FCUSB_IF.MySettings.Save()
        DetectDeviceEvent()
    End Sub

    Private Sub mi_mode_menu_DropDownOpening(sender As Object, e As EventArgs) Handles mi_mode_menu.DropDownOpening
        MenuMode_UncheckAll()
        MenuMode_CheckVerifyAndBitOptons()
        Dim CurrentMode = FCUSB_IF.MySettings.OPERATION_MODE
        For Each mode_menu In MyModeMenuItems
            If DirectCast(mode_menu.Tag, DeviceMode) = CurrentMode Then
                mode_menu.Checked = True
                Exit For
            End If
        Next
        If IsAnyDeviceBusy() Then
            mi_mode_menu.DropDownItems.Cast(Of ToolStripItem)().ToList().ForEach(Sub(item) item.Enabled = False)
        ElseIf (Me.FCUSB Is Nothing OrElse (Not Me.FCUSB.IS_CONNECTED)) Then
            mi_mode_menu.DropDownItems.Cast(Of ToolStripItem)().ToList().ForEach(Sub(item) item.Enabled = True)
        Else 'FCUSB is connected and is not busy
            mi_mode_menu.DropDownItems.Cast(Of ToolStripItem)().ToList().ForEach(Sub(item) item.Enabled = True)
            Dim SupportedModes() As DeviceMode = GetSupportedModes(Me.FCUSB)
            For Each mode_menu In MyModeMenuItems
                If Array.IndexOf(SupportedModes, DirectCast(mode_menu.Tag, DeviceMode)) = -1 Then
                    mode_menu.Enabled = False 'Hardware does not support this mode
                Else
                    mode_menu.Enabled = True
                End If
            Next
            If (Me.FCUSB.HWBOARD = FCUSB_BOARD.Professional_PCB5) Then
                mi_1V8.Enabled = True : mi_3V3.Enabled = True
            ElseIf (Me.FCUSB.HWBOARD = FCUSB_BOARD.Mach1) Then
                mi_1V8.Enabled = True : mi_3V3.Enabled = True
            Else
                mi_1V8.Enabled = False : mi_3V3.Enabled = False
            End If
        End If
    End Sub

    Private Sub MenuMode_UncheckAll()
        mi_1V8.Checked = False
        mi_3V3.Checked = False
        mi_bitswap_none.Checked = False
        mi_bitswap_8bit.Checked = False
        mi_bitswap_16bit.Checked = False
        mi_bitswap_32bit.Checked = False
        mi_bitendian_big_32.Checked = False
        mi_bitendian_big_16.Checked = False
        mi_bitendian_little_16.Checked = False
        mi_bitendian_little_8.Checked = False
        mi_other_modes.Checked = False
        For Each mode_menu In MyModeMenuItems
            mode_menu.Checked = False
        Next
    End Sub

    Private Sub MenuMode_CheckVerifyAndBitOptons()
        mi_verify.Checked = FCUSB_IF.MySettings.VERIFY_WRITE
        Select Case FCUSB_IF.MySettings.BIT_SWAP
            Case Utilities.BitSwapMode.None
                mi_bitswap_none.Checked = True
            Case Utilities.BitSwapMode.Bits_8
                mi_bitswap_8bit.Checked = True
            Case Utilities.BitSwapMode.Bits_16
                mi_bitswap_16bit.Checked = True
            Case Utilities.BitSwapMode.Bits_32
                mi_bitswap_32bit.Checked = True
        End Select
        Select Case FCUSB_IF.MySettings.BIT_ENDIAN
            Case Utilities.BitEndianMode.BigEndian16
                mi_bitendian_big_32.Checked = True
            Case Utilities.BitEndianMode.BigEndian16
                mi_bitendian_big_16.Checked = True
            Case Utilities.BitEndianMode.LittleEndian32_16bit
                mi_bitendian_little_16.Checked = True
            Case Utilities.BitEndianMode.LittleEndian32_8bit
                mi_bitendian_little_8.Checked = True
        End Select
        Select Case FCUSB_IF.MySettings.VOLT_SELECT
            Case FCUSB_DEVICE.Voltage.V1_8
                mi_1V8.Checked = True
            Case FCUSB_DEVICE.Voltage.V3_3
                mi_3V3.Checked = True
        End Select
    End Sub

#End Region

#Region "Script / Language / Tools Menu"

    Private Sub mi_script_menu_DropDownOpening(sender As Object, e As EventArgs) Handles mi_script_menu.DropDownOpening
        Try
            If IsAnyDeviceBusy() Then
                For Each item In DirectCast(sender, ToolStripMenuItem).DropDownItems
                    If item.GetType Is GetType(ToolStripMenuItem) Then
                        DirectCast(item, ToolStripMenuItem).Enabled = False
                    End If
                Next
            Else
                For Each item In DirectCast(sender, ToolStripMenuItem).DropDownItems
                    If item.GetType Is GetType(ToolStripMenuItem) Then
                        DirectCast(item, ToolStripMenuItem).Enabled = True
                    End If
                Next
                If mi_script_selected.DropDownItems.Count = 0 Then
                    mi_script_selected.Enabled = False
                Else
                    mi_script_selected.Enabled = True
                End If
            End If
        Catch ex As Exception
        End Try
    End Sub

    Private Sub mi_Language_DropDownOpening(sender As Object, e As EventArgs) Handles mi_Language.DropDownOpening
        Try
            If IsAnyDeviceBusy() Then
                For Each item In DirectCast(sender, ToolStripMenuItem).DropDownItems
                    If item.GetType Is GetType(ToolStripMenuItem) Then
                        DirectCast(item, ToolStripMenuItem).Enabled = False
                    End If
                Next
            Else
                For Each item In DirectCast(sender, ToolStripMenuItem).DropDownItems
                    If item.GetType Is GetType(ToolStripMenuItem) Then
                        DirectCast(item, ToolStripMenuItem).Enabled = True
                    End If
                Next
            End If
            mi_language_english.Image = My.Resources.Resources.English
            mi_language_spanish.Image = My.Resources.Resources.spain
            mi_language_french.Image = My.Resources.Resources.france
            mi_language_portuguese.Image = My.Resources.Resources.portugal
            mi_language_russian.Image = My.Resources.Resources.russia
            mi_language_chinese.Image = My.Resources.Resources.china
            mi_language_italian.Image = My.Resources.Resources.Italy
            mi_langauge_german.Image = My.Resources.Resources.german
            Select Case FCUSB_IF.MySettings.LanguageName.ToUpper
                Case "English".ToUpper
                    mi_language_english.Image = My.Resources.Resources.English_sel
                Case "Spanish".ToUpper
                    mi_language_spanish.Image = My.Resources.Resources.spain_sel
                Case "French".ToUpper
                    mi_language_french.Image = My.Resources.Resources.france_sel
                Case "Portuguese".ToUpper
                    mi_language_portuguese.Image = My.Resources.Resources.portugal_sel
                Case "Russian".ToUpper
                    mi_language_russian.Image = My.Resources.Resources.russia_sel
                Case "Chinese".ToUpper
                    mi_language_chinese.Image = My.Resources.Resources.china_sel
                Case "Italian".ToUpper
                    mi_language_italian.Image = My.Resources.Resources.Italy_sel
                Case "German".ToUpper
                    mi_langauge_german.Image = My.Resources.Resources.german_sel
            End Select
        Catch ex As Exception
        End Try
    End Sub

    Private Sub mi_tools_menu_DropDownOpening(sender As Object, e As EventArgs) Handles mi_tools_menu.DropDownOpening
        If TabContainsMemDevice(MyTabs.SelectedTab) Then 'We are on a memory device
            Dim selected_mem = DirectCast(MyTabs.SelectedTab.Tag, (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
            Dim mem_dev = selected_mem.mem_dev
            If (Not mem_dev.IsBusy) And (Not mem_dev.IsTaskRunning) Then
                mi_erase_tool.Enabled = (Not mem_dev.ReadOnly)
                mi_create_img.Enabled = True
                mi_write_img.Enabled = True
                mi_nand_map.Enabled = False
                mi_device_info.Enabled = False
                mi_blank_check.Enabled = False
                If mem_dev.VendorMenu Is Nothing Then
                    mi_device_features.Enabled = False
                Else
                    mi_device_features.Enabled = True
                End If
                If mem_dev.PRG_IF.GetType() Is GetType(BSR_Programmer) Then
                    Dim PROG_IF As BSR_Programmer = DirectCast(mem_dev.PRG_IF, BSR_Programmer)
                    Dim PNOR_IF As P_NOR = PROG_IF.MyFlashDevice
                    mi_create_img.Enabled = False
                    mi_write_img.Enabled = False
                    If PROG_IF.CFI.IS_VALID Then mi_device_info.Enabled = True
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.PARALLEL_NAND Then
                    Dim PNAND_IF As PNAND_Programmer = DirectCast(mem_dev.PRG_IF, PNAND_Programmer)
                    mi_nand_map.Enabled = True
                    If PNAND_IF.ONFI.IS_VALID Then mi_device_info.Enabled = True
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.SERIAL_NAND Then
                    mi_nand_map.Enabled = True
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.SERIAL_NOR Then
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.SERIAL_QUAD Then
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.PARALLEL_NOR Then
                    Dim PROG_IF As PARALLEL_NOR = DirectCast(mem_dev.PRG_IF, PARALLEL_NOR)
                    Dim PNOR_IF As P_NOR = PROG_IF.MyFlashDevice
                    If PROG_IF.CFI?.IS_VALID Then mi_device_info.Enabled = True
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.SERIAL_SWI Then
                    mi_erase_tool.Enabled = False
                    mi_create_img.Enabled = False
                    mi_write_img.Enabled = False
                    mi_nand_map.Enabled = False
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.HYPERFLASH Then
                    Dim PROG_IF As HF_Programmer = DirectCast(mem_dev.PRG_IF, HF_Programmer)
                    If PROG_IF.CFI?.IS_VALID Then mi_device_info.Enabled = True
                    mi_erase_tool.Enabled = True
                    mi_create_img.Enabled = False
                    mi_write_img.Enabled = False
                    mi_nand_map.Enabled = False
                    Exit Sub 'Accept the above
                ElseIf mem_dev.FlashType = MemoryType.EMMC Then
                    Dim PROG_IF As EMMC_Programmer = DirectCast(mem_dev.PRG_IF, EMMC_Programmer)
                    mi_device_info.Enabled = (PROG_IF.MyFlashStatus = DeviceStatus.Supported)
                    mi_erase_tool.Enabled = True
                    mi_create_img.Enabled = False
                    mi_write_img.Enabled = False
                    mi_nand_map.Enabled = False
                    mi_device_features.Enabled = False
                    mi_blank_check.Enabled = False
                    Exit Sub
                ElseIf mem_dev.FlashType = MemoryType.OTP_EPROM Then
                    mi_erase_tool.Enabled = False
                    mi_create_img.Enabled = False
                    mi_write_img.Enabled = False
                    mi_blank_check.Enabled = True
                    Exit Sub
                End If
            End If
        End If
        mi_erase_tool.Enabled = False
        mi_create_img.Enabled = False
        mi_write_img.Enabled = False
        mi_nand_map.Enabled = False
        mi_device_features.Enabled = False
        mi_device_info.Enabled = False
        mi_blank_check.Enabled = False
    End Sub

    Private Sub mi_nand_map_Click(sender As Object, e As EventArgs) Handles mi_nand_map.Click
        Try
            Dim selected_mem = MyTabs_GetSelectedTuple()
            If selected_mem.mem_dev Is Nothing Then Exit Sub
            If selected_mem.mem_dev.FlashType = MemoryType.SERIAL_NAND Then
                Dim SNAND_IF As SPINAND_Programmer = CType(selected_mem.mem_dev.PRG_IF, SPINAND_Programmer)
                Dim nand As SPI_NAND = SNAND_IF.MyFlashDevice
                Dim pages_per_block As UInt16 = CUShort(nand.Block_Size \ nand.PAGE_SIZE)
                Dim n_layout As NAND_LAYOUT_TOOL.NANDLAYOUT_STRUCTURE = FCUSB_IF.NAND_LayoutTool.GetStructure(nand)
                Dim n As New NAND_Block_Management(SNAND_IF)
                n.SetDeviceParameters(nand.NAME, nand.PAGE_SIZE + nand.PAGE_EXT, pages_per_block, nand.BLOCK_COUNT, n_layout)
                n.ShowDialog()
            ElseIf selected_mem.mem_dev.FlashType = MemoryType.PARALLEL_NAND Then
                Dim PNAND_IF As PNAND_Programmer = CType(selected_mem.mem_dev.PRG_IF, PNAND_Programmer)
                Dim nand As P_NAND = PNAND_IF.MyFlashDevice
                Dim n_layout As NAND_LAYOUT_TOOL.NANDLAYOUT_STRUCTURE = FCUSB_IF.NAND_LayoutTool.GetStructure(nand)
                Dim n As New NAND_Block_Management(PNAND_IF)
                n.SetDeviceParameters(nand.NAME, nand.PAGE_SIZE + nand.PAGE_EXT, nand.PAGE_COUNT, nand.BLOCK_COUNT, n_layout)
                n.ShowDialog()
            End If
            If selected_mem.mem_dev.FlashType = MemoryType.SERIAL_NAND Then
                Dim SNAND_IF As SPINAND_Programmer = CType(selected_mem.mem_dev.PRG_IF, SPINAND_Programmer)
                SNAND_IF.BlockManager.ProcessMap()
                selected_mem.mem_control.InitMemoryDevice(selected_mem.mem_dev)
                selected_mem.mem_control.SetupExtendedLayout()
                StatusMessages_LoadMemoryDevices()
            ElseIf selected_mem.mem_dev.FlashType = MemoryType.PARALLEL_NAND Then
                Dim PNAND_IF As PNAND_Programmer = CType(selected_mem.mem_dev.PRG_IF, PNAND_Programmer)
                PNAND_IF.BlockManager.ProcessMap()
                selected_mem.mem_control.InitMemoryDevice(selected_mem.mem_dev)
                selected_mem.mem_control.SetupExtendedLayout()
                StatusMessages_LoadMemoryDevices()
            End If
        Catch ex As Exception
        End Try
    End Sub


#End Region

#Region "Form Events"

    Private Sub mi_main_menu_DropDownOpening(sender As Object, e As EventArgs) Handles mi_main_menu.DropDownOpening
        If IsAnyDeviceBusy() Then
            mi_usb_performance.Enabled = False
            mi_detect.Enabled = False
            mi_repeat.Enabled = False
            mi_refresh.Enabled = False
            Exit Sub
        End If
        mi_detect.Enabled = (Me.FCUSB IsNot Nothing AndAlso Me.FCUSB.IS_CONNECTED)
        mi_repeat.Enabled = (MyLastOperation IsNot Nothing)
        mi_refresh.Enabled = (FCUSB_IF.MEM_IF.DeviceCount > 0)
        If FCUSB IsNot Nothing Then
            If Me.FCUSB.IS_CONNECTED AndAlso Me.FCUSB.HWBOARD = FCUSB_BOARD.Mach1 Then
                mi_usb_performance.Enabled = True
            ElseIf Me.FCUSB.IS_CONNECTED AndAlso Me.FCUSB.HWBOARD = FCUSB_BOARD.Professional_PCB5 Then
                mi_usb_performance.Enabled = True
            Else
                mi_usb_performance.Enabled = False
            End If
        Else
            mi_usb_performance.Enabled = False
        End If
    End Sub

    Private Sub EmbLogo_DoubleClick(sender As Object, e As EventArgs) Handles pb_logo.DoubleClick
        If Me.Cursor = Cursors.Hand Then
            Dim sInfo As New ProcessStartInfo("https://www.embeddedcomputers.net/")
            Process.Start(sInfo)
        End If
    End Sub

    Private Sub EmbLogo_MouseLeave(sender As Object, e As EventArgs) Handles pb_logo.MouseLeave
        Me.Cursor = Cursors.Arrow
    End Sub

    Private Sub EmbLogo_MouseMove(sender As Object, e As MouseEventArgs) Handles pb_logo.MouseMove
        Dim x As Integer = (Me.Width \ 2) - 130
        If e.X >= x AndAlso e.X <= x + 222 Then
            Me.Cursor = Cursors.Hand
        Else
            Me.Cursor = Cursors.Arrow
        End If
    End Sub

    Private Sub Main_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing
        FCUSB_IF.MySettings.Save()
        AppClosing()
    End Sub

    Private Sub cmd_console_clear_Click(sender As Object, e As EventArgs) Handles cmd_console_clear.Click
        ConsoleBox.Items.Clear()
    End Sub

    Private Sub mi_mode_settings_Click(sender As Object, e As EventArgs) Handles mi_mode_settings.Click
        Dim f As New FrmSettings()
        f.ECC_FEATURE_ENABLED = (LicenseStatus = LicenseStatusEnum.LicensedValid)
        f.ShowDialog()
        FCUSB_IF.MySettings.Save() 'Saves all settings to registry
        If FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND Then
            For i = 0 To FCUSB_IF.MEM_IF.DeviceCount - 1
                Dim mem_dev As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(i)
                If mem_dev IsNot Nothing Then
                    If mem_dev.FlashType = MemoryType.SERIAL_NAND Then
                        Dim SNAND_IF As SPINAND_Programmer = CType(mem_dev.PRG_IF, SPINAND_Programmer)
                        Dim selected_mem = MyTabs_GetDeviceTab(mem_dev)
                        selected_mem.mem_control?.SetupExtendedLayout()
                        StatusMessages_LoadMemoryDevices()
                        If FCUSB_IF.MySettings.SPI_NAND_DISABLE_ECC Then
                            SNAND_IF.ECC_ENABLED = False
                        Else
                            SNAND_IF.ECC_ENABLED = True
                        End If
                    End If
                End If
            Next
        ElseIf FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND Then
            For i = 0 To FCUSB_IF.MEM_IF.DeviceCount - 1
                Dim dv As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(i)
                If dv IsNot Nothing AndAlso dv.FlashType = MemoryType.PARALLEL_NAND Then
                    Dim selected_mem = MyTabs_GetDeviceTab(dv)
                    selected_mem.mem_control?.SetupExtendedLayout()
                    StatusMessages_LoadMemoryDevices()
                End If
            Next
        End If
    End Sub

    Private Sub mi_verify_Click(sender As Object, e As EventArgs) Handles mi_verify.Click
        mi_verify.Checked = Not mi_verify.Checked
        FCUSB_IF.MySettings.VERIFY_WRITE = mi_verify.Checked
        Dim device_tuples() = MyTabs_GetDeviceTuples()
        If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
        For Each device_tuple In device_tuples
            device_tuple.mem_control.VERIFY_WRITE = mi_verify.Checked
        Next
    End Sub

    Private Sub mi_bitswap_none_Click(sender As Object, e As EventArgs) Handles mi_bitswap_none.Click
        FCUSB_IF.MySettings.BIT_SWAP = Utilities.BitSwapMode.None
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_bitswap_8bit_Click(sender As Object, e As EventArgs) Handles mi_bitswap_8bit.Click
        FCUSB_IF.MySettings.BIT_SWAP = Utilities.BitSwapMode.Bits_8
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_bitswap_16bit_Click(sender As Object, e As EventArgs) Handles mi_bitswap_16bit.Click
        FCUSB_IF.MySettings.BIT_SWAP = Utilities.BitSwapMode.Bits_16
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_bitswap_32bit_Click(sender As Object, e As EventArgs) Handles mi_bitswap_32bit.Click
        FCUSB_IF.MySettings.BIT_SWAP = Utilities.BitSwapMode.Bits_32
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_endian_big_Click(sender As Object, e As EventArgs) Handles mi_bitendian_big_32.Click
        FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.BigEndian32
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_bitendian_big_16_Click(sender As Object, e As EventArgs) Handles mi_bitendian_big_16.Click
        FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.BigEndian16
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_endian_16bit_Click(sender As Object, e As EventArgs) Handles mi_bitendian_little_16.Click
        FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.LittleEndian32_16bit
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_endian_8bit_Click(sender As Object, e As EventArgs) Handles mi_bitendian_little_8.Click
        FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.LittleEndian32_8bit
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_1V8_Click(sender As Object, e As EventArgs) Handles mi_1V8.Click
        VCC_Enable1V8()
    End Sub

    Private Sub mi_3V3_Click(sender As Object, e As EventArgs) Handles mi_3V3.Click
        VCC_Enable3V3()
    End Sub

    Private Sub VCC_Enable1V8()
        Try
            mi_1V8.Checked = True
            mi_3V3.Checked = False
            FCUSB_IF.MySettings.VOLT_SELECT = FCUSB_DEVICE.Voltage.V1_8
            Me.FCUSB?.USB_VCC_ON(FCUSB_DEVICE.Voltage.V1_8)
            FCUSB_IF.MySettings.Save()
            PrintConsole(String.Format(RM.GetString("voltage_set_to"), "1.8v"))
            Dim t As New Threading.Thread(AddressOf VCC_UpdateLogic)
            t.Name = "setLogicVoltTd"
            t.Start()
        Catch ex As Exception
        End Try
    End Sub

    Private Sub VCC_Enable3V3()
        Try
            mi_1V8.Checked = False
            mi_3V3.Checked = True
            FCUSB_IF.MySettings.VOLT_SELECT = FCUSB_DEVICE.Voltage.V3_3
            Me.FCUSB?.USB_VCC_ON(FCUSB_DEVICE.Voltage.V3_3)
            FCUSB_IF.MySettings.Save()
            PrintConsole(String.Format(RM.GetString("voltage_set_to"), "3.3v"))
            Dim t As New Threading.Thread(AddressOf VCC_UpdateLogic)
            t.Name = "setLogicVoltTd"
            t.Start()
        Catch ex As Exception
        End Try
    End Sub

    Private Sub VCC_UpdateLogic()
        If Me.FCUSB IsNot Nothing Then
            Dim Logic As New FlashcatLogic(FCUSB_IF, Me.FCUSB)
            Logic.UpdateLogic(FCUSB_IF.MySettings.VOLT_SELECT)
        End If
    End Sub

    Private Sub mi_detect_Click(sender As Object, e As EventArgs) Handles mi_detect.Click
        DetectDeviceEvent()
    End Sub

    Private Sub DetectDeviceEvent()
        MyLastOperation = Nothing
        MyLastMemoryDevice = Nothing
        mi_jtag_menu.Visible = False
        ClearStatusMessage()
        UnloadActiveScript()
        RemoveStatusMessage(RM.GetString("gui_active_script"))
        Me.FCUSB?.Disconnect()
    End Sub

    Private Sub mi_exit_Click(sender As Object, e As EventArgs) Handles mi_exit.Click
        Me.Close()
    End Sub

    Private Sub mi_refresh_Click(sender As Object, e As EventArgs) Handles mi_refresh.Click
        MyTabs_RefreshAll()
    End Sub

    Private Sub mi_usb_performance_Click(sender As Object, e As EventArgs) Handles mi_usb_performance.Click
        Try
            Dim device = FCUSB_IF.GetDevice()
            If device Is Nothing OrElse Not device.IS_CONNECTED Then Exit Sub
            Dim frm_usb As New FrmPerformance
            frm_usb.SetUsbDevice(device)
            frm_usb.ShowDialog()
        Catch ex As Exception
        End Try
    End Sub

#End Region

#Region "Backup Tool"
    Private BACKUP_OPERATION_RUNNING As Boolean = False
    Private BACKUP_FILE As String = ""

    Private Class NAND_CONFIG
        Public Property flash_name As String
        Public Property flash_size As Long
        Public Property page_size As UInt16
        Public Property oob_size As UInt16
        Public Property block_count As Integer
        Public Property block_size As Integer
        Public Property chipid As String
        Public Property page_count As Integer

        Sub New(file_data() As Byte)
            Dim config_file() As String = Utilities.Bytes.ToCharStringArray(file_data)
            Me.flash_name = GetNandCfgParam("MEMORY_DEVICE", config_file.ToArray)
            Me.flash_size = CLng(GetNandCfgParam("FLASH_SIZE", config_file.ToArray))
            Me.page_size = CUShort(GetNandCfgParam("PAGE_SIZE", config_file.ToArray))
            Me.oob_size = CUShort(GetNandCfgParam("OOB_SIZE", config_file.ToArray))
            Me.block_count = CInt(GetNandCfgParam("BLOCK_COUNT", config_file.ToArray))
            Me.block_size = CInt(GetNandCfgParam("BLOCK_SIZE", config_file.ToArray))
            Me.chipid = GetNandCfgParam("ID", config_file.ToArray)
            Me.page_count = CInt(GetNandCfgParam("PAGE_COUNT", config_file.ToArray))
        End Sub

        Sub New()

        End Sub

        Public Function Save() As Byte()
            Dim InfoFile As New List(Of String)
            InfoFile.Add("[MEMORY_DEVICE]" & flash_name)
            InfoFile.Add("[FLASH_SIZE]" & flash_size.ToString)
            InfoFile.Add("[PAGE_SIZE]" & page_size.ToString)
            InfoFile.Add("[OOB_SIZE]" & oob_size.ToString)
            InfoFile.Add("[BLOCK_COUNT]" & block_count.ToString)
            InfoFile.Add("[BLOCK_SIZE]" & block_size.ToString)
            InfoFile.Add("[ID]" & chipid)
            InfoFile.Add("[PAGE_COUNT]" & page_count.ToString)
            Dim s() As String = InfoFile.ToArray
            Return Utilities.Bytes.FromCharStringArray(s)
        End Function

        Private Function GetNandCfgParam(ParamName As String, File() As String) As String
            For Each line In File
                If line.StartsWith("[" & ParamName & "]") Then
                    Dim x As Integer = ParamName.Length + 2
                    Return line.Substring(x)
                End If
            Next
            Return String.Empty
        End Function

    End Class

    Private Function ZIP_GetFile(archive As ZipArchive, filename As String) As Byte()
        Dim zipfile As ZipArchiveEntry = archive.GetEntry(filename)
        Using nand_main As New IO.BinaryReader(zipfile.Open)
            Return nand_main.ReadBytes(CInt(zipfile.Length))
        End Using
        Return Nothing
    End Function

    Private Function ZIP_SetFile(archive As ZipArchive, filename As String, filedata() As Byte) As Boolean
        If filedata Is Nothing Then Return False
        Dim zipfile As ZipArchiveEntry = archive.CreateEntry(filename)
        Using nand_main As New IO.BinaryWriter(zipfile.Open)
            nand_main.Write(filedata)
        End Using
        Return True
    End Function

    Private Sub CreateImage_Click(sender As Object, e As EventArgs) Handles mi_create_img.Click
        Dim t As New Threading.Thread(AddressOf CreateFlashImgThread)
        t.Name = "ImgCreatorTd"
        t.Start()
    End Sub

    Private Sub LoadImage_Click(sender As Object, e As EventArgs) Handles mi_write_img.Click
        Dim OpenMe As New OpenFileDialog
        OpenMe.AddExtension = True
        OpenMe.InitialDirectory = DefaultLocation
        OpenMe.Title = RM.GetString("gui_open_img")
        OpenMe.CheckPathExists = True
        Dim FcFname As String = RM.GetString("gui_compressed_img") & " (*.zip)|*.zip"
        Dim AllF As String = "All files (*.*)|*.*"
        OpenMe.Filter = FcFname & "|" & AllF
        If (OpenMe.ShowDialog = DialogResult.OK) Then
            BACKUP_FILE = OpenMe.FileName
            Dim t As New Threading.Thread(AddressOf LoadFlashImgThread)
            t.Name = "ImgLoaderTd"
            t.Start()
        End If
    End Sub

    Private Sub CreateFlashImgThread()
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev Is Nothing Then Exit Sub
        Dim fcusb_usb = selected_mem.mem_dev.PRG_IF.GetUsbDevice()
        Try
            fcusb_usb.USB_LEDBlink()
            Backup_Start()
            If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND) Then
                PrintNandFlashDetails(selected_mem.mem_dev)
                NANDBACKUP_SaveImage(selected_mem)
            ElseIf (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                PrintNandFlashDetails(selected_mem.mem_dev)
                NANDBACKUP_SaveImage(selected_mem)
            Else 'normal flash
                NORBACKUP_SaveImage(selected_mem)
            End If
        Catch ex As Exception
        Finally
            If selected_mem.mem_dev IsNot Nothing Then
                fcusb_usb.USB_LEDOn()
                selected_mem.mem_control.SetProgress(0)
            End If
            Backup_Stop()
        End Try
    End Sub

    Private Sub LoadFlashImgThread()
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev Is Nothing Then Exit Sub
        Dim fcusb_usb = selected_mem.mem_dev.PRG_IF.GetUsbDevice()
        Try
            fcusb_usb.USB_LEDBlink()
            Backup_Start()
            If FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND Then
                NANDBACKUP_LoadImage(selected_mem)
            ElseIf FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND Then
                NANDBACKUP_LoadImage(selected_mem)
            Else
                NORBACKUP_LoadImage(selected_mem)
            End If
        Catch ex As Exception
        Finally
            If selected_mem.mem_dev IsNot Nothing Then
                fcusb_usb.USB_LEDOn()
                selected_mem.mem_control.SetProgress(0)
            End If
            Backup_Stop()
        End Try
    End Sub

    Private Sub Backup_Start()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() Backup_Start())
        Else
            MyTabs_DisabledControls(True)
            BACKUP_OPERATION_RUNNING = True
        End If
    End Sub

    Private Sub Backup_Stop()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() Backup_Stop())
        Else
            MyTabs_EnableControls()
            MyTabs_RefreshAll()
            BACKUP_OPERATION_RUNNING = False
        End If
    End Sub

    Private Sub PrintNandFlashDetails(mem_dev As MemoryDeviceInstance)
        Dim mem_name As String
        Dim flash_size As Long
        Dim page_size As UInt16
        Dim spare_size As UInt16
        Dim block_size As Integer
        If mem_dev.FlashType = MemoryType.SERIAL_NAND Then
            Dim SNAND_IF As SPINAND_Programmer = CType(mem_dev.PRG_IF, SPINAND_Programmer)
            mem_name = SNAND_IF.MyFlashDevice.NAME
            flash_size = SNAND_IF.MyFlashDevice.FLASH_SIZE
            page_size = SNAND_IF.MyFlashDevice.PAGE_SIZE
            spare_size = SNAND_IF.MyFlashDevice.PAGE_EXT
            block_size = SNAND_IF.MyFlashDevice.Block_Size
        ElseIf mem_dev.FlashType = MemoryType.PARALLEL_NAND Then
            Dim PNAND_IF As PNAND_Programmer = CType(mem_dev.PRG_IF, PNAND_Programmer)
            mem_name = PNAND_IF.MyFlashDevice.NAME
            flash_size = PNAND_IF.MyFlashDevice.FLASH_SIZE
            page_size = PNAND_IF.MyFlashDevice.PAGE_SIZE
            spare_size = PNAND_IF.MyFlashDevice.PAGE_EXT
            block_size = PNAND_IF.MyFlashDevice.Block_Size
        Else
            Exit Sub
        End If
        MainApp.PrintConsole(RM.GetString("gui_creating_nand_file"))
        MainApp.PrintConsole("Memory device name: " & mem_name)
        MainApp.PrintConsole("Flash size: " & Format(flash_size, "#,###") & " bytes")
        MainApp.PrintConsole("Page size: " & Format(page_size, "#,###") & " bytes")
        MainApp.PrintConsole("Extended size: " & Format(spare_size, "#,###") & " bytes")
        MainApp.PrintConsole("Block size: " & Format(block_size, "#,###") & " bytes")
    End Sub

    Private Function PromptUserForSaveLocation(default_name As String) As String
        If Me.InvokeRequired Then
            Return CStr(Me.Invoke(Function() PromptUserForSaveLocation(default_name)))
        Else
            Dim SaveMe As New SaveFileDialog
            SaveMe.AddExtension = True
            SaveMe.InitialDirectory = DefaultLocation
            SaveMe.Title = RM.GetString("gui_select_location")
            SaveMe.CheckPathExists = True
            SaveMe.FileName = default_name
            Dim FcFname As String = RM.GetString("gui_compressed_img") & " (*.zip)|*.zip"
            Dim AllF As String = "All files (*.*)|*.*"
            SaveMe.Filter = FcFname & "|" & AllF
            If SaveMe.ShowDialog = DialogResult.OK Then
                Return SaveMe.FileName
            Else
                Return String.Empty
            End If
        End If
    End Function

    Private Sub NORBACKUP_SaveImage(mem_tuple As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        BACKUP_FILE = PromptUserForSaveLocation(mem_tuple.mem_dev.Name)
        If BACKUP_FILE.Equals("") Then Exit Sub
        Dim ZipOutputFile As New IO.FileInfo(BACKUP_FILE)
        If ZipOutputFile.Exists Then ZipOutputFile.Delete()
        Using new_zip_file As IO.FileStream = ZipOutputFile.Open(IO.FileMode.Create)
            Using archive As New ZipArchive(new_zip_file, ZipArchiveMode.Update)
                Dim zipfile As ZipArchiveEntry = archive.CreateEntry("Main.bin")
                Using main_bin As New IO.BinaryWriter(zipfile.Open)
                    Dim bytes_left As Long = mem_tuple.mem_dev.Size
                    Dim base_addr As Long = 0
                    Do While (bytes_left > 0)
                        Dim packet_size As Integer = CInt(Math.Min(Kb512, bytes_left))
                        Dim packet() As Byte = mem_tuple.mem_dev.ReadFlash(base_addr, packet_size)
                        main_bin.Write(packet)
                        base_addr += packet_size
                        bytes_left -= packet_size
                        Dim Percent As Integer = CInt(Math.Round(((mem_tuple.mem_dev.Size - bytes_left) / mem_tuple.mem_dev.Size) * 100))
                        mem_tuple.mem_control.SetProgress(Percent)
                        SetStatus(String.Format(RM.GetString("gui_reading_flash"), Format(base_addr, "#,###"), Format(mem_tuple.mem_dev.Size, "#,###"), Percent))
                    Loop
                End Using
            End Using
        End Using
        mem_tuple.mem_control.SetProgress(0)
        SetStatus(String.Format(RM.GetString("gui_img_saved_to_disk"), ZipOutputFile.Name))
    End Sub

    Private Sub NANDBACKUP_SaveImage(mem_tuple As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        Try
            mem_tuple.mem_dev.IsTaskRunning = True
            Dim nand_cfg As New NAND_CONFIG
            If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND) Then
                Dim m As P_NAND = CType(mem_tuple.mem_dev.PRG_IF, PNAND_Programmer).MyFlashDevice
                nand_cfg.flash_name = m.NAME
                nand_cfg.chipid = Hex(m.MFG_CODE).PadLeft(2, "0"c) & Hex(m.ID1).PadLeft(4, "0"c) & Hex(m.ID2).PadLeft(4, "0"c)
                nand_cfg.flash_size = m.FLASH_SIZE
                nand_cfg.page_size = m.PAGE_SIZE
                nand_cfg.oob_size = m.PAGE_EXT
                nand_cfg.block_count = m.BLOCK_COUNT
                nand_cfg.page_count = m.PAGE_COUNT
                nand_cfg.block_size = m.PAGE_COUNT * CInt(m.PAGE_SIZE + m.PAGE_EXT)
            ElseIf (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                Dim m As SPI_NAND = CType(mem_tuple.mem_dev.PRG_IF, SPINAND_Programmer).MyFlashDevice
                nand_cfg.flash_name = m.NAME
                nand_cfg.chipid = Hex(m.MFG_CODE).PadLeft(2, "0"c) & Hex(m.ID1).PadLeft(4, "0"c)
                nand_cfg.flash_size = m.FLASH_SIZE
                nand_cfg.page_size = m.PAGE_SIZE
                nand_cfg.oob_size = m.PAGE_EXT
                nand_cfg.block_count = m.BLOCK_COUNT
                nand_cfg.page_count = m.PAGE_COUNT
                nand_cfg.block_size = m.PAGE_COUNT * CInt(m.PAGE_SIZE + m.PAGE_EXT)
            Else
                Exit Sub
            End If
            BACKUP_FILE = PromptUserForSaveLocation(nand_cfg.flash_name)
            If String.IsNullOrEmpty(BACKUP_FILE) Then Exit Sub
            Dim ZipOutputFile As New IO.FileInfo(BACKUP_FILE)
            If ZipOutputFile.Exists Then ZipOutputFile.Delete()
            Using new_zip_file As IO.FileStream = ZipOutputFile.Open(IO.FileMode.Create)
                Using archive As New ZipArchive(new_zip_file, ZipArchiveMode.Update)
                    ZIP_SetFile(archive, "NAND.cfg", nand_cfg.Save)
                    Dim page_addr As Integer = 0
                    For block_index As Integer = 0 To nand_cfg.block_count - 1
                        If mem_tuple.mem_control.USER_HIT_CANCEL Then
                            SetStatus(RM.GetString("mc_mem_read_canceled"))
                            Exit Sub
                        End If
                        Dim Percent As Integer = CInt(Math.Round(((block_index + 1) / nand_cfg.block_count) * 100))
                        mem_tuple.mem_control.SetProgress(Percent)
                        SetStatus(String.Format(RM.GetString("nand_reading_block"), Format((block_index + 1), "#,###"), Format(nand_cfg.block_count, "#,###"), Percent))
                        Dim block_data(nand_cfg.block_size - 1) As Byte
                        If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND) Then
                            CType(mem_tuple.mem_dev.PRG_IF, PNAND_Programmer).NAND_ReadPages(page_addr, 0, block_data.Length, FlashArea.NAND_ALL, block_data)
                        ElseIf (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                            CType(mem_tuple.mem_dev.PRG_IF, SPINAND_Programmer).NAND_ReadPages(page_addr, 0, block_data.Length, FlashArea.NAND_ALL, block_data)
                        End If
                        page_addr += nand_cfg.page_count
                        ZIP_SetFile(archive, "BLOCK_" & (block_index + 1).ToString.PadLeft(4, "0"c), block_data)
                    Next
                End Using
            End Using
            mem_tuple.mem_control.SetProgress(0)
            SetStatus(String.Format(RM.GetString("gui_saved_img_to_disk"), ZipOutputFile.Name))
        Catch ex As Exception
        Finally
            mem_tuple.mem_dev.IsTaskRunning = False
        End Try
    End Sub
    'Reads a zip file and writes to the uncompress contents to an attached NOR Flash memory device
    Private Sub NORBACKUP_LoadImage(mem_tuple As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        Dim sector_count As Integer = mem_tuple.mem_dev.GetSectorCount()
        Dim bytes_left As Long = mem_tuple.mem_dev.Size
        Dim base_addr As Long = 0
        Dim ZipInputFile As New IO.FileInfo(BACKUP_FILE)
        Using zip_file As IO.FileStream = ZipInputFile.Open(IO.FileMode.Open)
            Using archive As New ZipArchive(zip_file, ZipArchiveMode.Read)
                Dim zipfile As ZipArchiveEntry = archive.GetEntry("Main.bin")
                Using nand_main As New IO.BinaryReader(zipfile.Open)
                    For i = 0 To sector_count - 1
                        Dim sector_size As Integer = mem_tuple.mem_dev.GetSectorSize(i)
                        Dim data_in() As Byte = nand_main.ReadBytes(sector_size)
                        If data_in Is Nothing Then Exit Sub
                        Dim WriteSuccess As Boolean = mem_tuple.mem_dev.WriteBytes(base_addr, data_in, FCUSB_IF.MySettings.VERIFY_WRITE, FCUSB_IF.MySettings.DISABLE_SE)
                        If Not WriteSuccess Then Exit Sub
                        bytes_left -= sector_size
                        base_addr += sector_size
                        Dim Percent As Integer = CInt(Math.Round(((mem_tuple.mem_dev.Size - bytes_left) / mem_tuple.mem_dev.Size) * 100))
                        mem_tuple.mem_control.SetProgress(Percent)
                        SetStatus(String.Format(RM.GetString("gui_writing_flash"), Format(base_addr, "#,###"), Format(mem_tuple.mem_dev.Size, "#,###"), Percent))
                    Next
                End Using
            End Using
        End Using
        mem_tuple.mem_control.SetProgress(0)
        SetStatus(RM.GetString("gui_img_successful"))
    End Sub
    'Reads a zip file and writes to the uncompress contents to an attached NAND Flash memory device
    Private Sub NANDBACKUP_LoadImage(mem_tuple As (mem_dev As MemoryDeviceInstance, mem_control As MemControl_Editor))
        Try
            Dim MyBlockManager As NAND_BLOCK_IF = Nothing
            If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND) Then
                Dim PNAND_IF As PNAND_Programmer = CType(mem_tuple.mem_dev.PRG_IF, PNAND_Programmer)
                MyBlockManager = PNAND_IF.BlockManager
            ElseIf (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                Dim SNAND_IF As SPINAND_Programmer = CType(mem_tuple.mem_dev.PRG_IF, SPINAND_Programmer)
                MainApp.PrintConsole("Disabling SPI NAND ECC")
                SNAND_IF.ECC_ENABLED = False
                Utilities.Sleep(20)
                MyBlockManager = SNAND_IF.BlockManager
            End If
            Dim ZipInputFile As New IO.FileInfo(BACKUP_FILE)
            Using zip_file As IO.FileStream = ZipInputFile.Open(IO.FileMode.Open)
                Using archive As New ZipArchive(zip_file, ZipArchiveMode.Read)
                    Dim nand_cfg_data() As Byte = ZIP_GetFile(archive, "NAND.cfg")
                    If nand_cfg_data Is Nothing Then SetStatus(RM.GetString("gui_not_valid_img")) : Exit Sub
                    Dim nand_cfg As New NAND_CONFIG(nand_cfg_data)
                    MainApp.PrintConsole(String.Format(RM.GetString("gui_programming_img"), nand_cfg.flash_name))
                    Dim pages_per_block As UInt16 = CUShort(nand_cfg.block_size \ nand_cfg.page_size)
                    Dim page_size_total As UInt16 = (nand_cfg.page_size + nand_cfg.oob_size)
                    Dim block_total As Integer = CInt(pages_per_block) * page_size_total
                    Dim total_pages As Integer = CInt(nand_cfg.flash_size \ nand_cfg.page_size)
                    Dim page_addr As Integer = 0 'Target page address
                    Dim BlocksToWrite As Integer = Math.Min(nand_cfg.block_count, MyBlockManager.VALID_BLOCKS)
                    For block_index As Integer = 0 To BlocksToWrite - 1
                        If mem_tuple.mem_control.USER_HIT_CANCEL Then SetStatus(RM.GetString("mc_wr_user_canceled")) : Exit Sub
                        Dim Percent As Integer = CInt(Math.Round(((block_index + 1) / nand_cfg.block_count) * 100))
                        mem_tuple.mem_control.SetProgress(Percent)
                        SetStatus(String.Format(RM.GetString("nand_writing_block"), Format((block_index + 1), "#,###"), Format(nand_cfg.block_count, "#,###"), Percent))
                        Dim block_data() As Byte = ZIP_GetFile(archive, "BLOCK_" & (block_index + 1).ToString.PadLeft(4, "0"c))
                        If block_data Is Nothing Then
                            SetStatus(String.Format(RM.GetString("nand_missing_block"), block_index)) : Exit Sub
                        End If
                        If NANDBACKUP_IsValid(block_data, nand_cfg.page_size, nand_cfg.oob_size) Then 'This block is valid, we are going
                            If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.PNAND) Then
                                Dim PNAND_IF As PNAND_Programmer = CType(mem_tuple.mem_dev.PRG_IF, PNAND_Programmer)
                                Dim phy_addr As Integer = PNAND_IF.BlockManager.GetPhysical(page_addr)
                                PNAND_IF.SectorErase_Physical(phy_addr)
                                If Not Utilities.IsByteArrayFilled(block_data, 255) Then 'We want to skip blank data
                                    PNAND_IF.WritePages_Physical(phy_addr, block_data, FlashArea.NAND_ALL)
                                End If
                            ElseIf (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                                Dim SNAND_IF As SPINAND_Programmer = CType(mem_tuple.mem_dev.PRG_IF, SPINAND_Programmer)
                                Dim phy_addr As Integer = SNAND_IF.BlockManager.GetPhysical(page_addr)
                                SNAND_IF.SectorErase_Physical(phy_addr)
                                If Not Utilities.IsByteArrayFilled(block_data, 255) Then 'We want to skip blank data
                                    SNAND_IF.WritePages_Physical(phy_addr, block_data, FlashArea.NAND_ALL)
                                End If
                            End If
                            page_addr += nand_cfg.page_count '64
                        End If
                    Next
                    mem_tuple.mem_control.SetProgress(0)
                    SetStatus(RM.GetString("gui_img_successful"))
                End Using
            End Using
        Catch ex As Exception
        Finally
            If (FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.SPI_NAND) Then
                Dim SNAND_IF As SPINAND_Programmer = CType(mem_tuple.mem_dev.PRG_IF, SPINAND_Programmer)
                SNAND_IF.ECC_ENABLED = Not FCUSB_IF.MySettings.SPI_NAND_DISABLE_ECC
            End If
        End Try
    End Sub
    'This uses the current settings to indicate if this block is valid
    Private Function NANDBACKUP_IsValid(block_data() As Byte, page_size As UInt16, oob_size As UInt16) As Boolean
        Try
            If FCUSB_IF.MySettings.NAND_BadBlockMode = BadBlockMarker.Disabled Then Return True
            Dim layout_main As UInt16
            Dim layout_oob As UInt16
            If FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Separated Then
                layout_main = page_size
                layout_oob = oob_size
            ElseIf FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Segmented_4 Then
                layout_main = (page_size \ 4US)
                layout_oob = (oob_size \ 4US)
            ElseIf FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Segmented_8 AndAlso (Not page_size = 512) Then
                layout_main = (page_size \ 8US)
                layout_oob = (oob_size \ 8US)
            Else
                layout_main = page_size
                layout_oob = oob_size
            End If
            Dim oob As New List(Of Byte()) 'contains oob
            Dim page_size_total As UInt16 = (layout_main + layout_oob)
            Dim page_count As Integer = block_data.Length \ page_size_total
            For i = 0 To page_count - 1
                Dim oob_data(layout_oob - 1) As Byte
                Array.Copy(block_data, i * page_size_total, oob_data, 0, oob_data.Length)
                oob.Add(oob_data)
            Next
            Dim page_one() As Byte = oob(0)
            Dim page_two() As Byte = oob(1)
            Dim page_last() As Byte = oob(oob.Count - 1)
            Dim valid_block As Boolean = True
            Dim markers As Integer = FCUSB_IF.MySettings.NAND_BadBlockMode
            If (markers And BadBlockMarker._1stByte_FirstPage) > 0 Then
                If Not ((page_one(0)) = 255) Then valid_block = False
            End If
            If (markers And BadBlockMarker._1stByte_SecondPage) > 0 Then
                If Not ((page_two(0)) = 255) Then valid_block = False
            End If
            If (markers And BadBlockMarker._1stByte_LastPage) > 0 Then
                If Not ((page_last(0)) = 255) Then valid_block = False
            End If
            If (markers And BadBlockMarker._6thByte_FirstPage) > 0 Then
                If Not ((page_one(5)) = 255) Then valid_block = False
            End If
            If (markers And BadBlockMarker._6thByte_SecondPage) > 0 Then
                If Not ((page_two(5)) = 255) Then valid_block = False
            End If
            Return valid_block
        Catch ex As Exception
            Return False
        End Try
    End Function

    Private Function IsValidAddress(base As Long, list() As Long) As Boolean
        For Each addr In list
            If addr = base Then Return False
        Next
        Return True
    End Function

#End Region

#Region "Status Bar"
    Private StatusBar_IsNormal As Boolean = True

    Public Sub StatusBar_SwitchToOperation(labels() As ToolStripStatusLabel)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() StatusBar_SwitchToOperation(labels))
        Else
            FlashStatusLabel.Visible = False
            While FlashStatus.Items.Count > 1
                FlashStatus.Items.RemoveAt(1)
            End While
            For Each item In labels
                FlashStatus.Items.Add(item)
            Next
            Application.DoEvents()
            StatusBar_IsNormal = False
        End If
    End Sub

    Public Sub StatusBar_SwitchToNormal()
        If Me.InvokeRequired Then
            Me.Invoke(Sub() StatusBar_SwitchToNormal())
        Else
            While FlashStatus.Items.Count > 1
                FlashStatus.Items.RemoveAt(1)
            End While
            FlashStatusLabel.Visible = True
            StatusBar_IsNormal = True
        End If
    End Sub

    Public Sub SetStatus(Msg As String)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() SetStatus(Msg))
        Else
            Me.FlashStatusLabel.Text = Msg
            Application.DoEvents()
        End If
    End Sub

    Public Sub OperationStarted(mem_ctrl As MemControl_Editor)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() OperationStarted(mem_ctrl))
        Else
            Dim selected_mem = MyTabs_GetSelectedTuple()
            If selected_mem.mem_dev Is Nothing Then Exit Sub
            If selected_mem.mem_control Is mem_ctrl Then
                StatusBar_SwitchToOperation(mem_ctrl.StatusLabels)
            End If
        End If
    End Sub

    Public Sub OperationStopped(mem_ctrl As MemControl_Editor)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() OperationStopped(mem_ctrl))
        Else
            Dim selected_mem = MyTabs_GetSelectedTuple()
            If selected_mem.mem_dev Is Nothing Then Exit Sub
            If selected_mem.mem_control Is mem_ctrl Then
                StatusBar_SwitchToNormal()
            End If
        End If
    End Sub

    Private Sub MyTabs_SelectedIndexChanged(sender As Object, e As EventArgs) Handles MyTabs.SelectedIndexChanged
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev IsNot Nothing Then
            If selected_mem.mem_control.IN_OPERATION Then
                StatusBar_SwitchToOperation(selected_mem.mem_control.StatusLabels)
            ElseIf (Not StatusBar_IsNormal) Then
                StatusBar_SwitchToNormal()
            End If
        Else
            StatusBar_SwitchToNormal()
        End If
    End Sub

    Public Sub SetProgress(memDevSelected As MemoryDeviceInstance, percent As Integer)
        Dim device_tuples() = MyTabs_GetDeviceTuples()
        If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Exit Sub
        For Each device_tuple In device_tuples
            If device_tuple.mem_dev Is memDevSelected Then
                device_tuple.mem_control.SetProgress(percent)
                Exit Sub
            End If
        Next
    End Sub

#End Region

#Region "Script Menu"

    Private Class script_option
        Public file_name As String
        Public jedec_id As UInt32
    End Class

    Private Delegate Sub onLoadScripts(JEDEC_ID As UInt32)
    Public Sub LoadScripts(JEDEC_ID As UInt32)
        If Me.InvokeRequired Then
            Dim n As New onLoadScripts(AddressOf LoadScripts)
            Me.Invoke(n, {JEDEC_ID})
        Else
            mi_script_selected.DropDownItems.Clear()
            MainApp.PrintConsole(RM.GetString("gui_script_checking"))
            Dim MyScripts() As AutoRunScript = GetCompatibleScripts(JEDEC_ID)
            Dim SelectScript As Integer = 0
            Dim ScriptToLoad As String = ""
            If MyScripts Is Nothing Then
                MainApp.PrintConsole(RM.GetString("gui_script_non_available"))
            ElseIf MyScripts.Length = 1 Then
                mi_script_selected.Enabled = True
                mi_script_load.Enabled = True
                mi_script_unload.Enabled = True
                Dim tsi As ToolStripMenuItem = CType(mi_script_selected.DropDownItems.Add(MyScripts(0).DeviceName), ToolStripMenuItem)
                tsi.Tag = New script_option With {.file_name = MyScripts(0).FileName, .jedec_id = JEDEC_ID}
                AddHandler tsi.Click, AddressOf LoadSelectedScript
                tsi.Checked = True
                ScriptToLoad = MyScripts(0).FileName
            Else 'Multiple scripts (choose preferrence)
                Dim pre_script_name As String = FCUSB_IF.MySettings.GetPrefferedScript(JEDEC_ID)
                mi_script_selected.Enabled = True
                mi_script_load.Enabled = True
                mi_script_unload.Enabled = True
                For i = 0 To MyScripts.Length - 1
                    Dim tsi As ToolStripMenuItem = CType(mi_script_selected.DropDownItems.Add(MyScripts(i).DeviceName), ToolStripMenuItem)
                    tsi.Tag = New script_option With {.file_name = MyScripts(i).FileName, .jedec_id = JEDEC_ID}
                    AddHandler tsi.Click, AddressOf LoadSelectedScript
                    If i = 0 OrElse pre_script_name.ToUpper.Equals(MyScripts(i).FileName) Then
                        tsi.Checked = True
                        SelectScript = i
                    End If
                Next
                ScriptToLoad = MyScripts(SelectScript).FileName
            End If
            If Not ScriptToLoad.Equals("") Then
                Dim ScriptPath As String = (New IO.FileInfo(MyLocation)).DirectoryName & "\Scripts\"
                Dim df As New IO.FileInfo(ScriptPath & ScriptToLoad)
                Dim script_text() As String = Utilities.FileIO.ReadFile(df.FullName)
                If script_text IsNot Nothing Then ScriptProcessor.RunScriptAsync(script_text)
            End If
        End If
    End Sub

    Private Function GetCompatibleScripts(CPUID As UInteger) As AutoRunScript()
        Try
            Dim ScriptList As New List(Of AutoRunScript)
            Dim ScriptPath As String = (New IO.FileInfo(MyLocation)).DirectoryName & "\Scripts\"
            Dim Autorun As New IO.FileInfo(ScriptPath & "autorun.ini")
            If Autorun.Exists Then
                Dim f() As String = Utilities.FileIO.ReadFile(Autorun.FullName)
                For Each line In f
                    line = Utilities.RemoveComment(line).Trim
                    If Not line.Equals("") Then
                        Dim autoline() As String = line.Split(CChar(":"))
                        Dim n As AutoRunScript
                        n.JEDECID = Utilities.HexToUInt(autoline(0))
                        n.FileName = autoline(1)
                        n.DeviceName = autoline(2)
                        ScriptList.Add(n)
                    End If
                Next
                If ScriptList.Count > 0 Then Return ScriptList.ToArray()
            End If
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Structure AutoRunScript
        Public JEDECID As UInt32 'the JEDEC ID this script is for
        Public DeviceName As String
        Public FileName As String
    End Structure

    Private Sub mi_script_unload_Click(sender As Object, e As EventArgs) Handles mi_script_unload.Click
        Try
            UnloadActiveScript()
            StatusMessages_LoadMemoryDevices()
            SetStatus(RM.GetString("gui_script_reset"))
        Catch ex As Exception
        End Try
    End Sub

    Private Sub RunActiveScript(scriptName As String)
        PrintConsole(String.Format(RM.GetString("gui_script_loading"), scriptName))
        Dim f As New IO.FileInfo(scriptName)
        If Not f.Exists Then
            SetStatus(RM.GetString("gui_script_can_not_load"))
            Exit Sub
        End If
        UnloadActiveScript()
        Dim script_text() As String = Utilities.FileIO.ReadFile(f.FullName)
        If script_text IsNot Nothing AndAlso ScriptProcessor.RunScriptAsync(script_text) Then
            UpdateStatusMessage(RM.GetString("gui_active_script"), f.Name)
            SetStatus(String.Format(RM.GetString("gui_script_loaded"), f.Name)) 'RM.GetString("fcusb_script_loaded")
            mi_script_unload.Enabled = True
        End If
    End Sub

    Private Sub UnloadActiveScript()
        ScriptProcessor.Unload()
        MyTabs_RemoveUserTabs()
        Application.DoEvents()
        RemoveScriptChecks()
        RemoveStatusMessage(RM.GetString("gui_active_script"))
    End Sub

    Private Sub mi_script_load_Click(sender As Object, e As EventArgs) Handles mi_script_load.Click
        Try
            Dim OpenMe As New OpenFileDialog
            OpenMe.AddExtension = True
            OpenMe.InitialDirectory = Application.StartupPath & "\Scripts\"
            OpenMe.Title = RM.GetString("gui_script_open")
            OpenMe.CheckPathExists = True
            Dim FcFname As String = "FlachcatUSB Scripts (*.fcs)|*.fcs"
            Dim AllF As String = "All files (*.*)|*.*"
            OpenMe.Filter = FcFname & "|" & AllF
            If OpenMe.ShowDialog = DialogResult.OK Then RunActiveScript(OpenMe.FileName)
        Catch ex As Exception
        End Try
    End Sub

    Private Sub LoadSelectedScript(sender As Object, e As EventArgs)
        Dim tsi As ToolStripMenuItem = CType(sender, ToolStripMenuItem)
        If (Not tsi.Checked) Then
            Dim scr_obj As script_option = DirectCast(tsi.Tag, script_option)
            RunActiveScript(Application.StartupPath & "\Scripts\" & scr_obj.file_name)
            RemoveScriptChecks()
            tsi.Checked = True
            FCUSB_IF.MySettings.SetPrefferedScript(scr_obj.file_name, scr_obj.jedec_id)
        End If
    End Sub

    Private Sub RemoveScriptChecks()
        Dim tsi As ToolStripMenuItem
        For Each tsi In mi_script_selected.DropDownItems
            tsi.Checked = False
        Next
    End Sub

#End Region

#Region "License"

    Private Sub mi_license_menu_Click(sender As Object, e As EventArgs) Handles mi_license_menu.Click
        Dim n As New FrmLicense
        n.ShowDialog()
        Dim licensed_to = FCUSB_IF.MySettings.LICENSED_TO
        Dim exp = FCUSB_IF.MySettings.LICENSE_EXP
        Dim key = FCUSB_IF.MySettings.LICENSE_KEY
        Dim crc = FCUSB_IF.MySettings.LICENSE_CRC
        LicenseSystem_Init(key, licensed_to, exp, crc)
        MyForm_LicenseInit()
    End Sub

    Private Sub MyForm_LicenseInit()
        Try
            Dim left_part As String = "FlashcatUSB (Build " & FC_BUILD & ")"
            Select Case LicenseStatus
                Case LicenseStatusEnum.NotLicensed
                    Me.Text = left_part & " - Personal Use Only"
                Case LicenseStatusEnum.LicenseExpired
                    Me.Text = left_part & " - LICENSE EXPIRED"
                Case LicenseStatusEnum.LicensedValid
                    Me.Text = left_part & " - Licensed to " & FCUSB_IF.MySettings.LICENSED_TO
            End Select
        Catch ex As Exception
        End Try
    End Sub

#End Region

#Region "JTAG"
    Private Delegate Sub cbJTAGMenu_SetItems(device_list() As String)
    Private Delegate Sub cbJTAGMenu_CheckIndex(index As Integer)

    Private Sub JTAG_Init(usb_dev As FCUSB_DEVICE)
        Dim JTAG As JTAG.JTAG_IF = FCUSB_IF.GetJTAG(usb_dev)
        If usb_dev.HasLogic Then
            JTAG.TCK_SPEED = DirectCast(FCUSB_IF.MySettings.JTAG_SPEED, JTAG.JTAG_SPEED)
        Else
            JTAG.TCK_SPEED = FlashcatUSB.JTAG.JTAG_SPEED._1MHZ
        End If
        If JTAG.Init() Then
            MainApp.PrintConsole(RM.GetString("jtag_setup"))
            UpdateStatusMessage(RM.GetString("device_mode"), "JTAG")
            Dim l As New List(Of String)
            For Each item In JTAG.Devices
                l.Add(item.ToString())
            Next
            JTAGMenu_SetItems(l.ToArray())
            JTAG_Select(0)
        Else
            Dim error_msg As String = RM.GetString("jtag_failed_to_connect")
            SetStatus(error_msg)
            UpdateStatusMessage(RM.GetString("device_mode"), error_msg)
            MainApp.PrintConsole(error_msg)
        End If
    End Sub

    Private Sub JTAGMenu_SetItems(device_list() As String)
        If Me.InvokeRequired Then
            Dim n As New cbJTAGMenu_SetItems(AddressOf JTAGMenu_SetItems)
            Me.Invoke(n, {device_list})
        Else
            mi_jtag_menu.Visible = True
            mi_jtag_menu.DropDownItems.Clear()
            If device_list IsNot Nothing AndAlso device_list.Length > 0 Then
                For i = 0 To device_list.Length - 1
                    Dim t As New ToolStripMenuItem
                    t.Text = device_list(i)
                    t.Tag = i
                    AddHandler t.Click, AddressOf JTAG_device_OnClick
                    mi_jtag_menu.DropDownItems.Add(t)
                Next
            End If
        End If
    End Sub

    Private Sub JTAGMenu_CheckIndex(index As Integer)
        If Me.InvokeRequired Then
            Dim n As New cbJTAGMenu_CheckIndex(AddressOf JTAGMenu_CheckIndex)
            Me.Invoke(n, {index})
        Else
            Dim c As ToolStripItemCollection = mi_jtag_menu.DropDownItems
            For i = 0 To c.Count - 1
                Dim tsi As ToolStripMenuItem = CType(c(i), ToolStripMenuItem)
                If i = index Then
                    tsi.Checked = True
                Else
                    tsi.Checked = False
                End If
            Next
        End If
    End Sub

    Private Sub JTAG_device_OnClick(sender As Object, e As EventArgs)
        Dim tsi As ToolStripMenuItem = CType(sender, ToolStripMenuItem)
        If tsi.Checked Then Exit Sub
        Dim new_index As Integer = CInt(tsi.Tag)
        JTAG_Select(new_index)
    End Sub
    'Selects a device on a JTAG chain
    Private Function JTAG_Select(index As Integer) As Boolean
        If Me.FCUSB Is Nothing Then
            PrintConsole("Error: can not select JTAG device (FlashcatUSB not connected)")
            Return False
        End If
        Dim JTAG As JTAG.JTAG_IF = FCUSB_IF.GetJTAG(Me.FCUSB)
        If (JTAG.Devices.Count > 0) AndAlso (index < JTAG.Devices.Count) Then
            If JTAG.Chain_IsValid Then
                JTAG.Chain_Select(index)
                JTAGMenu_CheckIndex(index)
                JTAG_LoadDefaultScript()
                Return True
            Else
                PrintConsole("JTAG chain is not valid, not all devices have BSDL loaded")
            End If
        Else
            PrintConsole("JTAG chain contains no devices")
        End If
        Return False
    End Function

    Private Sub JTAG_LoadDefaultScript()
        Try
            UnloadActiveScript()
            RemoveStatusMessage("Device")
            Dim JTAG As JTAG.JTAG_IF = FCUSB_IF.GetJTAG(Me.FCUSB)
            Dim index As Integer = JTAG.Chain_SelectedIndex
            If (Not (JTAG.Devices(index).IDCODE = 0)) Then
                GUI.UpdateStatusMessage("Device", JTAG.Devices(index).ToString())
                GUI.LoadScripts(JTAG.Devices(index).IDCODE)
            End If
        Catch ex As Exception
            PrintConsole("Unable to load default script for JTAG device")
        End Try
    End Sub

#End Region

    Public Sub USBDeviceConnected(usb_dev As FCUSB_DEVICE)
        Me.FCUSB = usb_dev
        Dim mode As DeviceMode = FCUSB_IF.MySettings.OPERATION_MODE
        If (mode = DeviceMode.SPI) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Serial Programmable Interface (SPI)")
        ElseIf (mode = DeviceMode.SQI) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Serial Programmable Interface (SQI)")
        ElseIf (mode = DeviceMode.SPI_EEPROM) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "SPI EEPROM")
            If FCUSB_IF.MySettings.SPI_EEPROM.Equals("") Then
                SetStatus("Device mode Set To SPI EEPROM, configure SPI settings Then click 'Detect'")
                Exit Sub
            End If
        ElseIf (mode = DeviceMode.P_EEPROM) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "PARALLEL EEPROM")
            If FCUSB_IF.MySettings.PARALLEL_EEPROM.Equals("") Then
                SetStatus("Device mode Set To PARALLEL EEPROM, configure parallel settings Then click 'Detect'")
                Exit Sub
            End If
        ElseIf (mode = DeviceMode.PRAW) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "PARALLEL ROM")
        ElseIf (mode = DeviceMode.SPI_NAND) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Serial Programmable Interface (SPI-NAND)")
        ElseIf (mode = DeviceMode.I2C_EEPROM) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Inter-Integrated Circuit (I²C)")
            If FCUSB_IF.MySettings.I2C_INDEX = 0 Then
                SetStatus(RM.GetString("device_mode_i2c")) '"Device mode set to I2C EEPROM, configure I2C settings then click 'Detect'"
                Exit Sub
            End If
        ElseIf (mode = DeviceMode.Microwire) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Microwire (3-wire EEPROM)")
        ElseIf (mode = DeviceMode.PNOR) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Parallel NOR mode")
        ElseIf (mode = DeviceMode.PNAND) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "Parallel NAND mode")
        ElseIf (mode = DeviceMode.FWH) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "FWH Flash")
        ElseIf (mode = DeviceMode.EPROM) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "EPROM mode")
        ElseIf (mode = DeviceMode.ONE_WIRE) Then
            UpdateStatusMessage(RM.GetString("device_mode"), "SWI mode")
        ElseIf mode = DeviceMode.JTAG Then
            UpdateStatusMessage(RM.GetString("device_mode"), "JTAG")
            JTAG_Init(Me.FCUSB)
            If (Me.FCUSB.HWBOARD = FCUSB_BOARD.Professional_PCB5) Then
                SetStatus(String.Format(RM.GetString("jtag_ready"), "FlashcatUSB Pro"))
            ElseIf (Me.FCUSB.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
                Me.FCUSB.USB_LEDOn()
                SetStatus(String.Format(RM.GetString("jtag_ready"), "FlashcatUSB XPORT"))
            Else
                SetStatus(String.Format(RM.GetString("jtag_ready"), "FlashcatUSB Classic"))
            End If
            Exit Sub 'JTAG can not detect memory device
        ElseIf mode = DeviceMode.HyperFlash Then
            UpdateStatusMessage(RM.GetString("device_mode"), "HyperFlash mode")
        ElseIf mode = DeviceMode.EMMC Then
            UpdateStatusMessage(RM.GetString("device_mode"), "eMMC mode")
        End If
        Dim connected_result = FCUSB_IF.DetectDevice(usb_dev, GetDeviceParams())
    End Sub

    Public Sub SetConnectionStatus()
        Try
            If Me.InvokeRequired Then
                Me.Invoke(Sub() SetConnectionStatus())
            Else
                If FCUSB_IF.ClosingTime Then Exit Sub
                StatusMessages_LoadMemoryDevices()
                If FCUSB_IF.GetDeviceCount() = 0 Then
                    Me.FCUSB = Nothing
                    statuspage_progress.Value = 0
                    statuspage_progress.Visible = False
                    mi_jtag_menu.Visible = False
                    Me.lblStatus.Text = RM.GetString("gui_fcusb_disconnected")
                    ClearStatusMessage()
                    UnloadActiveScript()
                    RemoveStatusMessage(RM.GetString("gui_active_script"))
                    If frm_vendor IsNot Nothing Then frm_vendor.Close() 'If the vendor form is open, close it
                    MyTabs_RemoveAll()
                Else
                    Me.lblStatus.Text = RM.GetString("gui_fcusb_connected")
                End If
            End If
        Catch ex As Exception
        End Try
    End Sub

    Public Sub OnNewDeviceConnected(mem_dev As MemoryDeviceInstance)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() OnNewDeviceConnected(mem_dev))
        Else
            Dim newTab As New TabPage("  " & GetTypeString(mem_dev.FlashType) & "  ")
            Dim MemControl As New MemControl_Editor
            MemControl.SetResourceManager(FCUSB_IF.MyResourceManager)
            MemControl.DefaultLocation = DefaultLocation

            AddHandler MemControl.WriteConsole, AddressOf PrintConsole
            AddHandler MemControl.SetStatus, AddressOf SetStatus
            AddHandler MemControl.OperationChanged, AddressOf MemControl_OperationChanged

            MemControl.SREC_DATAMODE = DirectCast(FCUSB_IF.MySettings.SREC_DATAMODE, SREC.RECORD_DATAWIDTH)
            MemControl.VERIFY_WRITE = FCUSB_IF.MySettings.VERIFY_WRITE
            MemControl.DISABLE_SE = FCUSB_IF.MySettings.DISABLE_SE
            MemControl.Width = newTab.Width
            MemControl.Height = newTab.Height
            MemControl.Anchor = AnchorStyles.Left Or AnchorStyles.Right Or AnchorStyles.Top Or AnchorStyles.Bottom
            MemControl.InitMemoryDevice(mem_dev)
            newTab.Tag = (mem_dev, MemControl)

            newTab.Controls.Add(MemControl)
            MyTabs.Controls.Add(newTab)
            MemControl.SetupExtendedLayout()
            mi_refresh.Enabled = True
            StatusMessages_LoadMemoryDevices()
            SetStatus(String.Format(RM.GetString("gui_fcusb_new_device"), mem_dev.Name))
            mem_dev.VendorMenu = Nothing
            Dim flash_vendor As VENDOR_FEATURE = VENDOR_FEATURE.NotSupported
            If mem_dev.PRG_IF.GetType Is GetType(SPI.SPI_Programmer) Then
                Dim SPI_IF As SPI.SPI_Programmer = CType(mem_dev.PRG_IF, SPI.SPI_Programmer)
                flash_vendor = SPI_IF.MyFlashDevice.VENDOR_SPECIFIC
            ElseIf mem_dev.PRG_IF.GetType Is GetType(SPI.SQI_Programmer) Then
                Dim SQI_IF As SPI.SQI_Programmer = CType(mem_dev.PRG_IF, SPI.SQI_Programmer)
                flash_vendor = SQI_IF.MyFlashDevice.VENDOR_SPECIFIC
            ElseIf mem_dev.PRG_IF.GetType Is GetType(PARALLEL_NOR) Then
                Dim NOR_IF As PARALLEL_NOR = CType(mem_dev.PRG_IF, PARALLEL_NOR)
                flash_vendor = NOR_IF.MyFlashDevice.VENDOR_SPECIFIC
            ElseIf mem_dev.PRG_IF.GetType Is GetType(Microwire_Programmer) Then
                Dim fcusb_usb = mem_dev.PRG_IF.GetUsbDevice()
                mem_dev.VendorMenu = New vendor_microchip_at21(fcusb_usb)
            End If
            If Not flash_vendor = VENDOR_FEATURE.NotSupported Then
                If (flash_vendor = FlashMemory.VENDOR_FEATURE.Micron) Then
                    mem_dev.VendorMenu = New vendor_micron(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.Spansion_FL) Then
                    mem_dev.VendorMenu = New vendor_spansion_FL(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.ISSI) Then
                    mem_dev.VendorMenu = New vendor_issi(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.Winbond) Then
                    mem_dev.VendorMenu = New vendor_winbond(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.Intel_01) Then
                    mem_dev.VendorMenu = New vendor_intel_01(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.AT45) Then
                    mem_dev.VendorMenu = New vendor_at45(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.AT28) Then
                    mem_dev.VendorMenu = New vendor_at28(mem_dev.PRG_IF)
                ElseIf (flash_vendor = FlashMemory.VENDOR_FEATURE.Macronix) Then
                    mem_dev.VendorMenu = New vendor_mxic(mem_dev.PRG_IF)
                End If
            End If
        End If
    End Sub

    Private Sub MemControl_OperationChanged(sender As Object, started As Boolean)
        Dim mem_ctrl As MemControl_Editor = DirectCast(sender, MemControl_Editor)
        If started Then
            OperationStarted(mem_ctrl)
        Else
            OperationStopped(mem_ctrl)
        End If
    End Sub

    Public Sub OnNewSkyworks(I2C_IF As I2C_Programmer)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() OnNewSkyworks(I2C_IF))
        Else
            Dim SkyworksCtrl As New Skyworks_Si514
            SkyworksCtrl.My_I2C_IF = I2C_IF
            SkyworksCtrl.Location = New Point(50, 0)
            Dim TabSky As New TabPage("  Skyworks Si514  ")
            TabSky.Name = "SKY"
            TabSky.Controls.Add(SkyworksCtrl)
            Me.MyTabs.TabPages.Add(TabSky)
        End If
    End Sub

    Public Sub OnNewATF750C(GAL_IF As GAL_Programmer)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() OnNewATF750C(GAL_IF))
        Else
            Dim ATF750Ctrl As New GAL_ATF750C
            ATF750Ctrl.My_GAL_IF = GAL_IF
            ATF750Ctrl.Location = New Point(50, 0)
            Dim TabATF As New TabPage("  Atmel ATF750C  ")
            TabATF.Name = "ATF750C"
            TabATF.Controls.Add(ATF750Ctrl)
            Me.MyTabs.TabPages.Add(TabATF)
        End If
    End Sub

    Private Sub mi_erase_tool_Click(sender As Object, e As EventArgs) Handles mi_erase_tool.Click
        Dim t As New Threading.Thread(AddressOf EraseChipThread)
        t.Name = "tdChipErase"
        t.Start()
    End Sub

    Private Sub EraseChipThread()
        Try
            Dim selected_mem = MyTabs_GetSelectedTuple()
            If selected_mem.mem_dev Is Nothing Then Exit Sub
            Dim fcusb_usb = selected_mem.mem_dev.PRG_IF.GetUsbDevice()
            fcusb_usb.USB_LEDBlink()
            If MsgBox(RM.GetString("mc_erase_warning"), MsgBoxStyle.YesNo, String.Format(RM.GetString("mc_erase_confirm"), selected_mem.mem_dev.Name)) = MsgBoxResult.Yes Then
                MainApp.PrintConsole(String.Format(RM.GetString("mc_erase_command_sent"), selected_mem.mem_dev.Name))
                SetStatus(RM.GetString("mem_erasing_device"))
                selected_mem.mem_control.DisableControls(False)
                selected_mem.mem_dev.EraseFlash()
                selected_mem.mem_dev.WaitUntilReady()
                selected_mem.mem_control.EnableControls()
                selected_mem.mem_control.RefreshView()
            End If
            fcusb_usb.USB_LEDOn()
            SetStatus(RM.GetString("mem_erase_device_success"))
            mi_erase_tool.Enabled = True
        Catch ex As Exception
        End Try
    End Sub

    Private frm_vendor As Form

    Private Sub mi_device_features_Click(sender As Object, e As EventArgs) Handles mi_device_features.Click
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev Is Nothing Then Exit Sub
        If selected_mem.mem_dev.VendorMenu Is Nothing Then Exit Sub
        Dim title_text = "Vendor specific / device configuration"
        frm_vendor = New Form With {.Text = title_text}
        If selected_mem.mem_dev.VendorMenu.GetType Is GetType(vendor_microchip_at21) Then
            Dim at21 = DirectCast(selected_mem.mem_dev.VendorMenu, vendor_microchip_at21)
            RemoveHandler at21.CloseVendorForm, AddressOf mi_close_vendor_form
            AddHandler at21.CloseVendorForm, AddressOf mi_close_vendor_form
        End If
        frm_vendor.Width = DirectCast(selected_mem.mem_dev.VendorMenu, Control).Width
        frm_vendor.Height = DirectCast(selected_mem.mem_dev.VendorMenu, Control).Height
        frm_vendor.AutoSize = True
        frm_vendor.FormBorderStyle = FormBorderStyle.FixedSingle
        frm_vendor.ShowIcon = False
        frm_vendor.ShowInTaskbar = False
        frm_vendor.MaximizeBox = False
        frm_vendor.MinimizeBox = False
        frm_vendor.Controls.Add(DirectCast(selected_mem.mem_dev.VendorMenu, Control))
        frm_vendor.StartPosition = FormStartPosition.CenterParent
        frm_vendor.ShowDialog()
        frm_vendor = Nothing
    End Sub

    Private Sub mi_close_vendor_form(sender As Object)
        Try
            frm_vendor.Close()
        Catch ex As Exception
        End Try
    End Sub

    Private Sub mi_cfi_info_Click(sender As Object, e As EventArgs) Handles mi_device_info.Click
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev Is Nothing Then Exit Sub
        Dim frmDeviceInfo As New Form With {.Width = 330, .Height = 10}
        frmDeviceInfo.FormBorderStyle = FormBorderStyle.FixedSingle
        frmDeviceInfo.ShowIcon = False
        frmDeviceInfo.ShowInTaskbar = False
        frmDeviceInfo.MaximizeBox = False
        frmDeviceInfo.StartPosition = FormStartPosition.CenterParent
        Dim lbl_cfg_list As New List(Of Label)
        Dim lbl_sub1_list As New List(Of Label)
        Dim lbl_sub2_list As New List(Of Label)
        Dim flash_cfi As NOR_CFI = Nothing
        Dim flash_onfi As NAND_ONFI = Nothing
        Dim emmc_device As Boolean = False
        Dim flash_emmc As (CSD As Byte(), XCSD As Byte()) = Nothing

        If selected_mem.mem_dev.PRG_IF.GetType() Is GetType(BSR_Programmer) Then
            flash_cfi = CType(selected_mem.mem_dev.PRG_IF, BSR_Programmer).CFI
        ElseIf selected_mem.mem_dev.PRG_IF.GetType() Is GetType(PNAND_Programmer) Then
            flash_onfi = CType(selected_mem.mem_dev.PRG_IF, PNAND_Programmer).ONFI
        ElseIf selected_mem.mem_dev.PRG_IF.GetType() Is GetType(PARALLEL_NOR) Then
            flash_cfi = CType(selected_mem.mem_dev.PRG_IF, PARALLEL_NOR).CFI
        ElseIf selected_mem.mem_dev.PRG_IF.GetType() Is GetType(HF_Programmer) Then
            flash_cfi = CType(selected_mem.mem_dev.PRG_IF, HF_Programmer).CFI
        ElseIf selected_mem.mem_dev.PRG_IF.GetType() Is GetType(EMMC_Programmer) Then
            flash_emmc = CType(selected_mem.mem_dev.PRG_IF, EMMC_Programmer).GetFlashInfo()
            emmc_device = True
        Else
            Exit Sub
        End If
        If flash_cfi IsNot Nothing Then
            frmDeviceInfo.Text = "Common Flash Interface (CFI)"
            lbl_cfg_list.Add(New Label With {.Text = "Minimum VCC for program/erase: " & flash_cfi.VCC_MIN_PROGERASE & " V"})
            lbl_cfg_list.Add(New Label With {.Text = "Maxiumum VCC for program/erase: " & flash_cfi.VCC_MAX_PROGERASE & " V"})
            lbl_cfg_list.Add(New Label With {.Text = "Minimum VPP for program/erase: " & flash_cfi.VPP_MIN_PROGERASE & " V"})
            lbl_cfg_list.Add(New Label With {.Text = "Maxiumum VPP for program/erase: " & flash_cfi.VPP_MAX_PROGERASE & " V"})
            lbl_cfg_list.Add(New Label With {.Text = "Typical word programing time: " & flash_cfi.WORD_WRITE_TIMEOUT & " µs"})
            lbl_cfg_list.Add(New Label With {.Text = "Typical max. buffer write time-out: " & flash_cfi.BUFFER_WRITE_TIMEOUT & " µs"})
            lbl_cfg_list.Add(New Label With {.Text = "Typical block erase time-out: " & flash_cfi.BLOCK_ERASE_TIMEOUT & " ms"})
            lbl_cfg_list.Add(New Label With {.Text = "Typical full chip erase time-out: " & flash_cfi.ERASE_TIMEOUT & " ms"})
            lbl_cfg_list.Add(New Label With {.Text = "Maximum word program time-out: " & flash_cfi.WORD_WRITE_MAX_TIMEOUT & " µs"})
            lbl_cfg_list.Add(New Label With {.Text = "Maximum buffer write time-out: " & flash_cfi.BUFFER_WRITE_MAX_TIMEOUT & " µs"})
            lbl_cfg_list.Add(New Label With {.Text = "Maximum block erase time-out: " & flash_cfi.BLOCK_ERASE_MAX_TIMEOUT & " seconds"})
            lbl_cfg_list.Add(New Label With {.Text = "Maximum chip erase time-out: " & flash_cfi.ERASE_MAX_TIMEOUT & " seconds"})
            lbl_cfg_list.Add(New Label With {.Text = "Device size: " & Format(flash_cfi.DEVICE_SIZE, "#,###") & " bytes"})
            lbl_cfg_list.Add(New Label With {.Text = "Data bus interface: " & flash_cfi.DESCRIPTION})
            lbl_cfg_list.Add(New Label With {.Text = "Write buffer size: " & flash_cfi.WRITE_BUFFER_SIZE & " bytes"})
        ElseIf flash_onfi IsNot Nothing Then
            frmDeviceInfo.Text = "Open NAND Flash Interface"
            lbl_cfg_list.Add(New Label With {.Text = "Device Manufacturer: " & flash_onfi.DEVICE_MFG})
            lbl_cfg_list.Add(New Label With {.Text = "Device Model: " & flash_onfi.DEVICE_MODEL})
            lbl_cfg_list.Add(New Label With {.Text = "Page size: " & flash_onfi.PAGE_SIZE})
            lbl_cfg_list.Add(New Label With {.Text = "Spare size: " & flash_onfi.SPARE_SIZE})
            lbl_cfg_list.Add(New Label With {.Text = "Pages per block: " & flash_onfi.PAGES_PER_BLOCK})
            lbl_cfg_list.Add(New Label With {.Text = "Blocks per LUN: " & flash_onfi.BLOCKS_PER_LUN})
            lbl_cfg_list.Add(New Label With {.Text = "LUN count: " & flash_onfi.LUN_COUNT})
            lbl_cfg_list.Add(New Label With {.Text = "Bits per cell: " & flash_onfi.BITS_PER_CELL})
        ElseIf emmc_device Then
            frmDeviceInfo.Text = "EMMC Device Information"
            Dim EMMC_IF = CType(selected_mem.mem_dev.PRG_IF, EMMC_Programmer)
            Dim XCSD() As Byte = flash_emmc.XCSD
            Dim CSD() As Byte = flash_emmc.CSD

            Dim sector_count = (CInt(XCSD(215)) << 24) Or (CInt(XCSD(214)) << 16) Or (CInt(XCSD(213)) << 8) Or CInt(XCSD(212))
            Dim available_size = (CLng(sector_count) * 512)
            Dim mem_size_str = EMMC_IF.MyFlashDevice.FLASH_SIZE.ToString("#,###")
            lbl_cfg_list.Add(New Label With {.Text = "Device manufacturer: " & EMMC_IF.MyFlashDevice.NAME})
            lbl_cfg_list.Add(New Label With {.Text = "Device model: " & EMMC_IF.MyFlashDevice.PRODUCT_NAME})
            lbl_cfg_list.Add(New Label With {.Text = "Product revision: " & EMMC_IF.PRODUCT_REVISION})
            lbl_cfg_list.Add(New Label With {.Text = "Memory density: " & mem_size_str & " bytes [" & EMMC_IF.GetDensitySize() & "]"})
            lbl_cfg_list.Add(New Label With {.Text = "Actual device size: " & available_size.ToString("#,###") & " bytes"})
            lbl_cfg_list.Add(New Label With {.Text = "Block size: " & EMMC_IF.MyFlashDevice.PAGE_SIZE & " bytes"})
            '------ CSD REG ------
            lbl_sub1_list.Add(New Label With {.Text = "CSD structure [127:126]: " & csd_slice(CSD, 127, 126)})
            lbl_sub1_list.Add(New Label With {.Text = "System specification version [125:122]: " & csd_slice(CSD, 125, 122)})
            lbl_sub1_list.Add(New Label With {.Text = "Reserved [121:120]: " & csd_slice(CSD, 121, 120)})
            lbl_sub1_list.Add(New Label With {.Text = "Data read access-time 1 [119:112]: " & csd_slice(CSD, 119, 112)})
            lbl_sub1_list.Add(New Label With {.Text = "Data read access-time 2 [111:104]: " & csd_slice(CSD, 111, 104)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. bus clock frequency [103:96]: " & csd_slice(CSD, 103, 96)})
            lbl_sub1_list.Add(New Label With {.Text = "Device command classes [95:84]: " & csd_slice(CSD, 95, 84)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. read data block length [83:80]: " & csd_slice(CSD, 83, 80)})
            lbl_sub1_list.Add(New Label With {.Text = "Partial blocks for read allowed [79:79]: " & csd_slice(CSD, 79, 79)})
            lbl_sub1_list.Add(New Label With {.Text = "Write block misalignment [78:78]: " & csd_slice(CSD, 78, 78)})
            lbl_sub1_list.Add(New Label With {.Text = "Read block misalignment [77:77]: " & csd_slice(CSD, 77, 77)})
            lbl_sub1_list.Add(New Label With {.Text = "DSR implemented[76:76]: " & csd_slice(CSD, 76, 76)})
            lbl_sub1_list.Add(New Label With {.Text = "Reserved [75:74]: " & csd_slice(CSD, 75, 74)})
            lbl_sub1_list.Add(New Label With {.Text = "Device size [73:62]: " & csd_slice(CSD, 73, 62)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. read current at VDD min.[61:59]: " & csd_slice(CSD, 61, 59)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. read current at VDD max. [58:56]: " & csd_slice(CSD, 58, 56)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. write current at VDD min. [55:53]: " & csd_slice(CSD, 55, 53)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. write current at VDD max. [52:50]: " & csd_slice(CSD, 52, 50)})
            lbl_sub1_list.Add(New Label With {.Text = "Device size multiplier [49:47]: " & csd_slice(CSD, 49, 47)})
            lbl_sub1_list.Add(New Label With {.Text = "Erase group size [46:42]: " & csd_slice(CSD, 46, 42)})
            lbl_sub1_list.Add(New Label With {.Text = "Erase group size multiplier [41:37]: " & csd_slice(CSD, 41, 37)})
            lbl_sub1_list.Add(New Label With {.Text = "Write protect group size [36:32]: " & csd_slice(CSD, 36, 32)})
            lbl_sub1_list.Add(New Label With {.Text = "Write protect group enable [31:31]: " & csd_slice(CSD, 31, 31)})
            lbl_sub1_list.Add(New Label With {.Text = "Manufacturer default ECC [30:29]: " & csd_slice(CSD, 30, 29)})
            lbl_sub1_list.Add(New Label With {.Text = "Write speed factor [28:26]: " & csd_slice(CSD, 28, 26)})
            lbl_sub1_list.Add(New Label With {.Text = "Max. write data block length [25:22]: " & csd_slice(CSD, 25, 22)})
            lbl_sub1_list.Add(New Label With {.Text = "Partial blocks for write allowed [21:21]: " & csd_slice(CSD, 21)})
            lbl_sub1_list.Add(New Label With {.Text = "Reserved [20:17]: " & csd_slice(CSD, 20, 17)})
            lbl_sub1_list.Add(New Label With {.Text = "Content protection application [16:16]: " & csd_slice(CSD, 16)})
            lbl_sub1_list.Add(New Label With {.Text = "File format group [15:15]: " & csd_slice(CSD, 15)})
            lbl_sub1_list.Add(New Label With {.Text = "Copy flag (OTP) [14:14]: " & csd_slice(CSD, 14)})
            lbl_sub1_list.Add(New Label With {.Text = "Permanent write protection [13:13]: " & csd_slice(CSD, 13, 13)})
            lbl_sub1_list.Add(New Label With {.Text = "Temporary write protection [12:12]: " & csd_slice(CSD, 12, 12)})
            lbl_sub1_list.Add(New Label With {.Text = "File format [11:10]: " & csd_slice(CSD, 11, 10)})
            lbl_sub1_list.Add(New Label With {.Text = "ECC code [9:8]: " & csd_slice(CSD, 9, 8)})
            lbl_sub1_list.Add(New Label With {.Text = "CRC [7:1]: " & csd_slice(CSD, 7, 1)})
            lbl_sub1_list.Add(New Label With {.Text = "Not used [0]: " & csd_slice(CSD, 0)})
            '------ ECSD REG ------
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [511:506]: " & xcsd_slice(XCSD, 511, 506)})
            lbl_sub2_list.Add(New Label With {.Text = "Extended Security Error Support [505]: " & xcsd_slice(XCSD, 505)})
            lbl_sub2_list.Add(New Label With {.Text = "Supported Command Sets [504]: " & xcsd_slice(XCSD, 504)})
            lbl_sub2_list.Add(New Label With {.Text = "HPI Features [503]: " & xcsd_slice(XCSD, 503, 503)})
            lbl_sub2_list.Add(New Label With {.Text = "Background operations support [502]: " & xcsd_slice(XCSD, 502)})
            lbl_sub2_list.Add(New Label With {.Text = "Max-packed READ commands [501]: " & xcsd_slice(XCSD, 501)})
            lbl_sub2_list.Add(New Label With {.Text = "Max-packed WRITE commands [500]: " & xcsd_slice(XCSD, 500)})
            lbl_sub2_list.Add(New Label With {.Text = "Data Tag Support [499]: " & xcsd_slice(XCSD, 499)})
            lbl_sub2_list.Add(New Label With {.Text = "Tag Unit Size [498]: " & xcsd_slice(XCSD, 498)})
            lbl_sub2_list.Add(New Label With {.Text = "Tag Resources Size [497]: " & xcsd_slice(XCSD, 497)})
            lbl_sub2_list.Add(New Label With {.Text = "Context management capabilities [496]: " & xcsd_slice(XCSD, 496)})
            lbl_sub2_list.Add(New Label With {.Text = "Large unit size [495]: " & xcsd_slice(XCSD, 495)})
            lbl_sub2_list.Add(New Label With {.Text = "Extended partitions attribute support [494]: " & xcsd_slice(XCSD, 494)})
            lbl_sub2_list.Add(New Label With {.Text = "Supported modes [493]: " & xcsd_slice(XCSD, 493)})
            lbl_sub2_list.Add(New Label With {.Text = "Field firmware update features [492]: " & xcsd_slice(XCSD, 492)})
            lbl_sub2_list.Add(New Label With {.Text = "Operation code timeout [491]: " & xcsd_slice(XCSD, 491)})
            lbl_sub2_list.Add(New Label With {.Text = "Field firmware update arguments [490:487]: " & xcsd_slice(XCSD, 490, 487)})
            lbl_sub2_list.Add(New Label With {.Text = "Barrier support [486]: " & xcsd_slice(XCSD, 486)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [485:309]: " & xcsd_slice(XCSD, 485, 309)})
            lbl_sub2_list.Add(New Label With {.Text = "CMD queuing support [308]: " & xcsd_slice(XCSD, 308)})
            lbl_sub2_list.Add(New Label With {.Text = "CMD queuing depth [307]: " & xcsd_slice(XCSD, 307)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [306]: " & xcsd_slice(XCSD, 306)})
            lbl_sub2_list.Add(New Label With {.Text = "Number of firmware sectors correctly programmed [305:302]: " & xcsd_slice(XCSD, 305, 302)})
            lbl_sub2_list.Add(New Label With {.Text = "Vendor proprietary health report [301:270]: " & xcsd_slice(XCSD, 301, 270)})
            lbl_sub2_list.Add(New Label With {.Text = "Device life time estimation type B [269]: " & xcsd_slice(XCSD, 269)})
            lbl_sub2_list.Add(New Label With {.Text = "Device life time estimation type A [268]: " & xcsd_slice(XCSD, 268)})
            lbl_sub2_list.Add(New Label With {.Text = "Pre EOL information [267]: " & xcsd_slice(XCSD, 267)})
            lbl_sub2_list.Add(New Label With {.Text = "Optimal read size [266]: " & xcsd_slice(XCSD, 266)})
            lbl_sub2_list.Add(New Label With {.Text = "Optimal write size [265]: " & xcsd_slice(XCSD, 265)})
            lbl_sub2_list.Add(New Label With {.Text = "Optimal trim unit size [264]: " & xcsd_slice(XCSD, 264)})
            lbl_sub2_list.Add(New Label With {.Text = "Device version [263:262]: " & xcsd_slice(XCSD, 263, 262)})
            lbl_sub2_list.Add(New Label With {.Text = "Firmware version [261:254]: " & xcsd_slice(XCSD, 261, 254)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 200MHz, DDR at VCC = 3.6V [253]: " & xcsd_slice(XCSD, 253)})
            lbl_sub2_list.Add(New Label With {.Text = "Cache size [252:249]: " & xcsd_slice(XCSD, 252, 249)})
            lbl_sub2_list.Add(New Label With {.Text = "Generic CMD6 timeout [248]: " & xcsd_slice(XCSD, 248)})
            lbl_sub2_list.Add(New Label With {.Text = "Power off notification(long) timeout [247]: " & xcsd_slice(XCSD, 247)})
            lbl_sub2_list.Add(New Label With {.Text = "Background operations status [246]: " & xcsd_slice(XCSD, 246)})
            lbl_sub2_list.Add(New Label With {.Text = "Number of correctly programmed sectors [245:242]: " & xcsd_slice(XCSD, 245, 242)})
            lbl_sub2_list.Add(New Label With {.Text = "1st initialization time after partitioning [241]: " & xcsd_slice(XCSD, 241)})
            lbl_sub2_list.Add(New Label With {.Text = "Cache Flushing Policy [240]: " & xcsd_slice(XCSD, 240)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 52MHz, DDR at 3.6V [239]: " & xcsd_slice(XCSD, 239)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 52MHz, DDR at 1.95V [238]: " & xcsd_slice(XCSD, 238)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 200MHz, at VCCQ = 1.95V, VCC = 3.6V [237]: " & xcsd_slice(XCSD, 237)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 200MHz, at VCCQ = 1.3V, VCC = 3.6V [236]: " & xcsd_slice(XCSD, 236)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Write Performance for 8bit at 52MHz in DDR mode [235]: " & xcsd_slice(XCSD, 235)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Read Performance for 8bit at 52MHz in DDR mode [234]: " & xcsd_slice(XCSD, 234)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [233]: " & xcsd_slice(XCSD, 233)})
            lbl_sub2_list.Add(New Label With {.Text = "TRIM Multiplier [232]: " & xcsd_slice(XCSD, 232)})
            lbl_sub2_list.Add(New Label With {.Text = "Secure Feature support [231]: " & xcsd_slice(XCSD, 231)})
            lbl_sub2_list.Add(New Label With {.Text = "Secure Erase Multiplier [230]: " & xcsd_slice(XCSD, 230)})
            lbl_sub2_list.Add(New Label With {.Text = "Secure TRIM Multiplier [229]: " & xcsd_slice(XCSD, 229)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot information [228]: " & xcsd_slice(XCSD, 228)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [227]: " & xcsd_slice(XCSD, 227)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot partition size [226]: " & xcsd_slice(XCSD, 226)})
            lbl_sub2_list.Add(New Label With {.Text = "Access size [225]: " & xcsd_slice(XCSD, 225)})
            lbl_sub2_list.Add(New Label With {.Text = "High-capacity erase unit size [224]: " & xcsd_slice(XCSD, 224)})
            lbl_sub2_list.Add(New Label With {.Text = "High-capacity erase timeout [223]: " & xcsd_slice(XCSD, 223)})
            lbl_sub2_list.Add(New Label With {.Text = "Reliable write sector count [222]: " & xcsd_slice(XCSD, 222)})
            lbl_sub2_list.Add(New Label With {.Text = "High-capacity write protect group size [221]: " & xcsd_slice(XCSD, 221)})
            lbl_sub2_list.Add(New Label With {.Text = "Sleep current (VCC) [220]: " & xcsd_slice(XCSD, 220)})
            lbl_sub2_list.Add(New Label With {.Text = "Sleep current (VCCQ) [219]: " & xcsd_slice(XCSD, 219)})
            lbl_sub2_list.Add(New Label With {.Text = "Production state awareness timeout [218]: " & xcsd_slice(XCSD, 218)})
            lbl_sub2_list.Add(New Label With {.Text = "Sleep / awake timeout [217]: " & xcsd_slice(XCSD, 217)})
            lbl_sub2_list.Add(New Label With {.Text = "Sleep Notification Timeout [216]: " & xcsd_slice(XCSD, 216)})
            lbl_sub2_list.Add(New Label With {.Text = "Sector Count [215:212]: " & xcsd_slice(XCSD, 215, 212)})
            lbl_sub2_list.Add(New Label With {.Text = "Sector Write Protection Information [211]: " & xcsd_slice(XCSD, 211)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Write Performance for 8bit at 52MHz [210]: " & xcsd_slice(XCSD, 210)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Read Performance 8bit at 52MHz [209]: " & xcsd_slice(XCSD, 209)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Write Performance for 8bit at 26MHz, for 4bit at 52MHz [208]: " & xcsd_slice(XCSD, 208)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Read Performance for 8 bit at 26MHz, for 4bit at 52MHz [207]: " & xcsd_slice(XCSD, 207)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Write Performance for 4bit at 26MHz [206]: " & xcsd_slice(XCSD, 206)})
            lbl_sub2_list.Add(New Label With {.Text = "Minimum Read Performance for 4bit at 26MHz [205]: " & xcsd_slice(XCSD, 205)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [204]: " & xcsd_slice(XCSD, 204)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 26MHz at 3.6V [203]: " & xcsd_slice(XCSD, 203)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 52MHz at 3.6V [202]: " & xcsd_slice(XCSD, 202)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 26MHz at 1.95V [201]: " & xcsd_slice(XCSD, 201)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class for 52MHz at 1.95V [200]: " & xcsd_slice(XCSD, 200)})
            lbl_sub2_list.Add(New Label With {.Text = "Partition switching timing [199]: " & xcsd_slice(XCSD, 199)})
            lbl_sub2_list.Add(New Label With {.Text = "Out-of-interrupt busy timing [198]: " & xcsd_slice(XCSD, 198)})
            lbl_sub2_list.Add(New Label With {.Text = "I/O Driver Strength [197]: " & xcsd_slice(XCSD, 197)})
            lbl_sub2_list.Add(New Label With {.Text = "Device Type [196]: " & xcsd_slice(XCSD, 196)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [195]: " & xcsd_slice(XCSD, 195)})
            lbl_sub2_list.Add(New Label With {.Text = "CSD structure version [194]: " & xcsd_slice(XCSD, 194)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [193]: " & xcsd_slice(XCSD, 193)})
            lbl_sub2_list.Add(New Label With {.Text = "Extended CSD revision [192]: " & xcsd_slice(XCSD, 192)})
            lbl_sub2_list.Add(New Label With {.Text = "Command Set [191]: " & xcsd_slice(XCSD, 191)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [190]: " & xcsd_slice(XCSD, 190)})
            lbl_sub2_list.Add(New Label With {.Text = "Command set revision [189]: " & xcsd_slice(XCSD, 189)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [188]: " & xcsd_slice(XCSD, 188)})
            lbl_sub2_list.Add(New Label With {.Text = "Power class [187]: " & xcsd_slice(XCSD, 187)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [186]: " & xcsd_slice(XCSD, 186)})
            lbl_sub2_list.Add(New Label With {.Text = "High-speed interface timing [185]: " & xcsd_slice(XCSD, 185)})
            lbl_sub2_list.Add(New Label With {.Text = "Strobe Support [184]: " & xcsd_slice(XCSD, 184)})
            lbl_sub2_list.Add(New Label With {.Text = "Bus width mode [183]: " & xcsd_slice(XCSD, 183)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [182]: " & xcsd_slice(XCSD, 182)})
            lbl_sub2_list.Add(New Label With {.Text = "Erased memory content [181]: " & xcsd_slice(XCSD, 181)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [180]: " & xcsd_slice(XCSD, 180)})
            lbl_sub2_list.Add(New Label With {.Text = "Partition configuration [179]: " & xcsd_slice(XCSD, 179)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot config protection [178]: " & xcsd_slice(XCSD, 178)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot bus Conditions [177]: " & xcsd_slice(XCSD, 177)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [176]: " & xcsd_slice(XCSD, 176)})
            lbl_sub2_list.Add(New Label With {.Text = "High-density erase group definition [175]: " & xcsd_slice(XCSD, 175)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot write protection status registers [174]: " & xcsd_slice(XCSD, 174)})
            lbl_sub2_list.Add(New Label With {.Text = "Boot area write protection register [173]: " & xcsd_slice(XCSD, 173)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [172]: " & xcsd_slice(XCSD, 172)})
            lbl_sub2_list.Add(New Label With {.Text = "User area write protection register [171]: " & xcsd_slice(XCSD, 171)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [170]: " & xcsd_slice(XCSD, 170)})
            lbl_sub2_list.Add(New Label With {.Text = "FW configuration [169]: " & xcsd_slice(XCSD, 169)})
            lbl_sub2_list.Add(New Label With {.Text = "RPMB Size [168]: " & xcsd_slice(XCSD, 168)})
            lbl_sub2_list.Add(New Label With {.Text = "Write reliability setting register [167]: " & xcsd_slice(XCSD, 167)})
            lbl_sub2_list.Add(New Label With {.Text = "Write reliability parameter register [166]: " & xcsd_slice(XCSD, 166)})
            lbl_sub2_list.Add(New Label With {.Text = "Start Sanitize operation [165]: " & xcsd_slice(XCSD, 165)})
            lbl_sub2_list.Add(New Label With {.Text = "Manually start background operations [164]: " & xcsd_slice(XCSD, 164)})
            lbl_sub2_list.Add(New Label With {.Text = "Enable background operations handshake [163]: " & xcsd_slice(XCSD, 163)})
            lbl_sub2_list.Add(New Label With {.Text = "H/W reset function [162]: " & xcsd_slice(XCSD, 162)})
            lbl_sub2_list.Add(New Label With {.Text = "HPI management [161]: " & xcsd_slice(XCSD, 161)})
            lbl_sub2_list.Add(New Label With {.Text = "Partitioning Support [160]: " & xcsd_slice(XCSD, 160)})
            lbl_sub2_list.Add(New Label With {.Text = "Max. Enhanced Area Size [159:157]: " & xcsd_slice(XCSD, 159, 157)})
            lbl_sub2_list.Add(New Label With {.Text = "Partitions attribute [156]: " & xcsd_slice(XCSD, 156)})
            lbl_sub2_list.Add(New Label With {.Text = "Partitioning Setting [155]: " & xcsd_slice(XCSD, 155)})
            lbl_sub2_list.Add(New Label With {.Text = "General Purpose Partition Size [154:143]: " & xcsd_slice(XCSD, 154, 143)})
            lbl_sub2_list.Add(New Label With {.Text = "Enhanced User Data Area Size [142:140]: " & xcsd_slice(XCSD, 142, 140)})
            lbl_sub2_list.Add(New Label With {.Text = "Enhanced User Data Start Address [139:136]: " & xcsd_slice(XCSD, 139, 136)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [135]: " & xcsd_slice(XCSD, 135)})
            lbl_sub2_list.Add(New Label With {.Text = "Bad Block Management mode [134]: " & xcsd_slice(XCSD, 134)})
            lbl_sub2_list.Add(New Label With {.Text = "Production state awareness [133]: " & xcsd_slice(XCSD, 133)})
            lbl_sub2_list.Add(New Label With {.Text = "Package Case Temperature is controlled [132]: " & xcsd_slice(XCSD, 132)})
            lbl_sub2_list.Add(New Label With {.Text = "Periodic Wake-up [131]: " & xcsd_slice(XCSD, 131)})
            lbl_sub2_list.Add(New Label With {.Text = "Program CID / CSD in DDR mode support [130]: " & xcsd_slice(XCSD, 130)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [129:128]: " & xcsd_slice(XCSD, 129, 128)})
            lbl_sub2_list.Add(New Label With {.Text = "Vendor Specific Fields [127:64]: " & xcsd_slice(XCSD, 127, 64)})
            lbl_sub2_list.Add(New Label With {.Text = "Native sector size [63]: " & xcsd_slice(XCSD, 63)})
            lbl_sub2_list.Add(New Label With {.Text = "Sector size emulation [62]: " & xcsd_slice(XCSD, 62)})
            lbl_sub2_list.Add(New Label With {.Text = "Sector size [61]: " & xcsd_slice(XCSD, 61)})
            lbl_sub2_list.Add(New Label With {.Text = "1st initialization after disabling sector size emulation [60]: " & xcsd_slice(XCSD, 60)})
            lbl_sub2_list.Add(New Label With {.Text = "Class 6 commands control [59]: " & xcsd_slice(XCSD, 59)})
            lbl_sub2_list.Add(New Label With {.Text = "Number of addressed group to be Released [58]: " & xcsd_slice(XCSD, 58)})
            lbl_sub2_list.Add(New Label With {.Text = "Exception events control [57:56]: " & xcsd_slice(XCSD, 57, 56)})
            lbl_sub2_list.Add(New Label With {.Text = "Exception events status [55:54]: " & xcsd_slice(XCSD, 55, 54)})
            lbl_sub2_list.Add(New Label With {.Text = "Extended partitions attribute [53:52]: " & xcsd_slice(XCSD, 53, 52)})
            lbl_sub2_list.Add(New Label With {.Text = "Context configuration [51:37]: " & xcsd_slice(XCSD, 51, 37)})
            lbl_sub2_list.Add(New Label With {.Text = "Packed command status [36]: " & xcsd_slice(XCSD, 36)})
            lbl_sub2_list.Add(New Label With {.Text = "Packed command failure index [35]: " & xcsd_slice(XCSD, 35)})
            lbl_sub2_list.Add(New Label With {.Text = "Power Off Notification [34]: " & xcsd_slice(XCSD, 34)})
            lbl_sub2_list.Add(New Label With {.Text = "Control to turn the Cache ON/OFF [33]: " & xcsd_slice(XCSD, 33)})
            lbl_sub2_list.Add(New Label With {.Text = "Flushing of the cache [32]: " & xcsd_slice(XCSD, 32)})
            lbl_sub2_list.Add(New Label With {.Text = "Control to turn the Barrier ON/OFF [31]: " & xcsd_slice(XCSD, 31)})
            lbl_sub2_list.Add(New Label With {.Text = "Mode config [30]: " & xcsd_slice(XCSD, 30)})
            lbl_sub2_list.Add(New Label With {.Text = "Mode operation codes [29]: " & xcsd_slice(XCSD, 29)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [28:27]: " & xcsd_slice(XCSD, 28, 27)})
            lbl_sub2_list.Add(New Label With {.Text = "FFU status [26]: " & xcsd_slice(XCSD, 26)})
            lbl_sub2_list.Add(New Label With {.Text = "Pre loading data size [25:22]: " & xcsd_slice(XCSD, 25, 22)})
            lbl_sub2_list.Add(New Label With {.Text = "Max. pre loading data size [21:18]: " & xcsd_slice(XCSD, 21, 18)})
            lbl_sub2_list.Add(New Label With {.Text = "Product state awareness enablement [17]: " & xcsd_slice(XCSD, 17)})
            lbl_sub2_list.Add(New Label With {.Text = "Secure Removal Type [16]: " & xcsd_slice(XCSD, 16)})
            lbl_sub2_list.Add(New Label With {.Text = "Command Queue Mode Enable [15]: " & xcsd_slice(XCSD, 15)})
            lbl_sub2_list.Add(New Label With {.Text = "Reserved [14:0]: " & xcsd_slice(XCSD, 14, 0)})
        End If

        Dim y As Integer = 8
        For Each cfi_label In lbl_cfg_list
            cfi_label.AutoSize = True
            cfi_label.Location = New Point(40, y)
            y += 18
            frmDeviceInfo.Controls.Add(cfi_label)
        Next

        If (lbl_sub1_list.Count > 0) Then
            Dim p_header As New Label With {.Text = "Register Field Parameters: "}
            p_header.Font = New Font(p_header.Font, FontStyle.Bold)
            p_header.Width = 160
            p_header.Location = New Point(40, y)
            frmDeviceInfo.Controls.Add(p_header)

            Dim rb1 As New RadioButton With {.Text = "CSD", .AutoSize = True}

            rb1.Location = New Point(200, y)
            Dim rb2 As New RadioButton With {.Text = "Extended CSD", .AutoSize = True}
            rb2.Location = New Point(260, y)

            frmDeviceInfo.Controls.Add(rb1)
            frmDeviceInfo.Controls.Add(rb2)

            rb1.BringToFront()
            rb2.BringToFront()

            y += 20
            Dim p As New Panel With {.Width = 350, .Height = 200}
            p.BackColor = Color.WhiteSmoke
            p.Location = New Point(20, y)
            p.AutoScroll = True
            p.BorderStyle = BorderStyle.FixedSingle

            Dim RefreshPanel As Action =
                    Sub()
                        p.SuspendLayout()
                        Try
                            p.Controls.Clear()
                            Dim scroll_y As Integer = 4
                            Dim source = If(rb1.Checked, lbl_sub1_list, lbl_sub2_list)
                            For Each csd_label As Label In source
                                csd_label.AutoSize = True
                                csd_label.Location = New Point(10, scroll_y)
                                scroll_y += 18
                                p.Controls.Add(csd_label)
                            Next
                        Finally
                            p.ResumeLayout()
                        End Try
                    End Sub
            AddHandler rb1.CheckedChanged, Sub()
                                               If rb1.Checked Then RefreshPanel()
                                           End Sub

            AddHandler rb2.CheckedChanged, Sub()
                                               If rb2.Checked Then RefreshPanel()
                                           End Sub
            frmDeviceInfo.Width += 75
            y += p.Height + 8

            Dim btnCopy As New Button With {.Text = "Copy values"}

            Dim CopyToClipboard As Action = Sub()
                                                Dim txtList As New List(Of String)
                                                txtList.Add("[GENERAL DEVICE INFORMATION]")
                                                For Each l1 As Label In lbl_cfg_list
                                                    txtList.Add(l1.Text)
                                                Next
                                                txtList.Add("[CSD Register]")
                                                For Each l2 As Label In lbl_sub1_list
                                                    txtList.Add(l2.Text)
                                                Next
                                                txtList.Add("[Extended CSD Register]")
                                                For Each l3 As Label In lbl_sub2_list

                                                    txtList.Add(l3.Text)
                                                Next
                                                My.Computer.Clipboard.SetText(String.Join(Environment.NewLine, txtList))
                                            End Sub

            AddHandler btnCopy.Click, Sub()
                                          CopyToClipboard()
                                      End Sub

            btnCopy.Location = New Point(20, y)
            y += 28
            frmDeviceInfo.Controls.Add(btnCopy)
            frmDeviceInfo.Controls.Add(p)
            p.BringToFront()
            rb1.Checked = True
        End If

        frmDeviceInfo.Height = y + 42
        frmDeviceInfo.ShowDialog()

    End Sub

    Private Function xcsd_slice(data() As Byte, end_ind As Integer, Optional start_ind As Integer = -1) As String
        If start_ind = -1 Then start_ind = end_ind
        If end_ind > 511 Or start_ind > 511 Then Return "0x0"
        If start_ind < 0 OrElse end_ind < 0 Then Return "0x0"
        Dim byteCount As Integer = (end_ind - start_ind) + 1
        Dim data_slice(byteCount - 1) As Byte
        Array.Copy(data, start_ind, data_slice, 0, byteCount)
        Array.Reverse(data_slice)
        Return "0x" & Utilities.Bytes.ToHexString(data_slice)
    End Function

    Private Function csd_slice(data() As Byte, end_ind As Integer, Optional start_ind As Integer = -1) As String
        If start_ind = -1 Then start_ind = end_ind
        If data Is Nothing Then Return "0x0"
        If start_ind < 0 OrElse end_ind < 0 Then Return "0x0"
        If end_ind < start_ind Then Return "0x0"
        Dim bitCount As Integer = end_ind - start_ind + 1
        Dim byteCount As Integer = CInt(Math.Ceiling(bitCount / 8))
        Dim value As ULong = 0UL
        For i As Integer = 0 To bitCount - 1
            Dim bitPos As Integer = start_ind + i
            Dim byteIndex As Integer = bitPos \ 8
            Dim bitIndex As Integer = bitPos Mod 8
            If byteIndex >= data.Length Then Exit For
            Dim bit As Integer = (data(byteIndex) >> bitIndex) And 1
            value = value Or (CULng(bit) << i)
        Next
        If bitCount = 1 Then
            Return If(value = 1, "0x1", "0x0")
        End If
        Return "0x" & value.ToString("X")
    End Function

    Private Sub Mi_blank_check_Click(sender As Object, e As EventArgs) Handles mi_blank_check.Click
        Try
            Dim td As New Threading.Thread(AddressOf eprom_blank_check)
            td.Name = "eBlankCheck"
            td.Start()
        Catch ex As Exception
        End Try
    End Sub

    Private Sub eprom_blank_check()
        Dim selected_mem = MyTabs_GetSelectedTuple()
        If selected_mem.mem_dev Is Nothing Then Exit Sub
        Dim fcusb_usb = selected_mem.mem_dev.PRG_IF.GetUsbDevice()
        Try
            SetStatus("Performing EPROM blank check")
            fcusb_usb.USB_LEDBlink()
            selected_mem.mem_control.DisableControls(False)
            Dim is_blank As Boolean = True
            Dim block_size As Integer = 32768
            Dim block_count As Integer = CInt(selected_mem.mem_dev.Size \ block_size)
            Dim data_addr As Long
            selected_mem.mem_control.SetProgress(0)
            For i = 0 To block_count - 1
                data_addr = i * block_size
                Dim progress As Integer = CInt((i / block_count) * 100)
                selected_mem.mem_control.SetProgress(progress)
                Dim d() As Byte = selected_mem.mem_dev.ReadFlash(data_addr, block_size)
                For x = 0 To d.Length - 1
                    If (Not d(x) = 255) Then
                        is_blank = False
                        data_addr += x
                        Exit For
                    End If
                Next
                If Not is_blank Then Exit For
            Next
            If is_blank Then
                MainApp.PrintConsole("Blank check performed: device is blank (erased)")
                SetStatus("EPROM device is blank (erased)")
            Else
                MainApp.PrintConsole("Blank check performed: device is not blank")
                SetStatus("EPROM device is not blank (0x" & Hex(data_addr).PadLeft(8, "0"c) & " contains data)")
            End If
        Catch ex As Exception
        Finally
            selected_mem.mem_control.SetProgress(0)
            selected_mem.mem_control.EnableControls()
            fcusb_usb.USB_LEDOn()
        End Try
    End Sub

    Private Function IsAnyDeviceBusy() As Boolean
        Dim device_tuples() = MyTabs_GetDeviceTuples()
        If device_tuples Is Nothing OrElse device_tuples.Length = 0 Then Return False
        For Each device_tuple In device_tuples
            If device_tuple.mem_control.IN_OPERATION Then Return True
        Next
        Return False
    End Function


End Class
