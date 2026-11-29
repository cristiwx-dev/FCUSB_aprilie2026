Public Class GAL_ATF750C
    Public My_GAL_IF As GAL_Programmer = Nothing

    Private ValidID As New List(Of String)

    Private Sub ATMEL_ATF750C_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DisableControls(False)
        gbDetect.Enabled = True
        cmdSecure.Enabled = False
        ValidID.Add("1FV750C000")
        ValidID.Add("1FV750C003")
        ValidID.Add("1FV750CL00")
        ValidID.Add("1FV750CL03")
        ValidID.Add("1FV750LVC0")
        ValidID.Add("1FV750C000")
        ValidID.Add("1FV750LVC3")
        ValidID.Add("1FV750C003")
        ValidID.Add("1FV750LVZ0")
        ValidID.Add("1FV750CL00")
        ValidID.Add("1FV750LVZ3")
        ValidID.Add("1FV750CL03")
    End Sub

    Private Sub cmdDetect_Click(sender As Object, e As EventArgs) Handles cmdDetect.Click
        gbBitstream.Enabled = False
        gbJED.Enabled = False
        cmdDetect.Enabled = False
        cmdEraseDevice.Enabled = False
        cmdSecure.Enabled = False
        MainApp.PrintConsole("GAL Programmer: executing detect part number sequence")
        Dim ID() As Byte = My_GAL_IF.ReadPES()
        If (ID Is Nothing OrElse ID.Length <> 10) Then
            MainApp.PrintConsole("GAL Programmer: hardware communication error")
        Else
            Dim ID_ASCII As String = Utilities.Bytes.ToChrString(ID)
            MainApp.PrintConsole("GAL Programmer: hardware returned '" & ID_ASCII & "'")
            If (ID_ASCII.Length = 10) AndAlso ValidID.Contains(ID_ASCII) Then
                MainApp.PrintConsole("GAL Programmer: sucessfully detected Atmel ATF750C CPLD device")
                MainApp.SetStatus("GAL Programmer: Detected ATF750C device")
                gbBitstream.Enabled = True
                gbJED.Enabled = True
                cmdDetect.Enabled = True
                cmdEraseDevice.Enabled = True
                cmdSecure.Enabled = True
            Else
                MainApp.SetStatus("GAL Programmer: ATF750C device not detected")
            End If
        End If
        cmdDetect.Enabled = True
    End Sub

    Private Sub cmdBitstream_Program_Click(sender As Object, e As EventArgs) Handles cmdBitstream_Program.Click
        DisableControls(False)
        Try
            Dim OpenMe As New OpenFileDialog
            OpenMe.AddExtension = True
            OpenMe.InitialDirectory = DefaultLocation
            OpenMe.Title = "Selected bitstream file to program"
            OpenMe.CheckPathExists = True
            OpenMe.Filter = "CPLD Bitstream (*.bit)|*.bit" & "|" & "All files (*.*)|*.*"
            If (OpenMe.ShowDialog = DialogResult.OK) Then
                Dim bit_data() As Byte = Utilities.FileIO.ReadBytes(OpenMe.FileName)
                If (bit_data.Length = My_GAL_IF.DeviceSize) Then
                    Dim t As New Threading.Thread(AddressOf ProgramTd)
                    t.Name = "tdCpldProg"
                    t.Start(bit_data)
                Else 'Error
                    MainApp.SetStatus("GAL Programmer: size of the bitstream does not match device")
                    Dim msg = String.Format("Selected file must be {0} bytes to match the number of fuses", My_GAL_IF.DeviceSize)
                    MsgBox(msg, MsgBoxStyle.Critical, "Error")
                    DisableControls(True)
                End If
            Else
                DisableControls(True)
            End If
        Catch ex As Exception
        Finally
        End Try
    End Sub

    Private Sub ProgramTd(input_data As Object)
        MainApp.SetStatus("Programming ATF750C")
        Dim bit_data() As Byte = CType(input_data, Byte())
        Dim result = My_GAL_IF.WriteData(0, bit_data)
        If result Then
            MainApp.SetStatus("ATF750C successfully programmed")
        Else
            MainApp.SetStatus("Error trying to program device")
        End If
        DisableControls(True)
    End Sub

    Private Sub cmdBitstreamRead_Click(sender As Object, e As EventArgs) Handles cmdBitstreamRead.Click
        DisableControls(False)
        Try
            Dim fuse_data() As Byte = My_GAL_IF.ReadData(0, 0)
            If (fuse_data IsNot Nothing) Then
                Dim SaveMe As New SaveFileDialog
                SaveMe.AddExtension = True
                SaveMe.InitialDirectory = DefaultLocation
                SaveMe.Title = "Select location to save bitstream file to"
                SaveMe.CheckPathExists = True
                SaveMe.FileName = "ATF750C.bit"
                SaveMe.Filter = "CPLD Bitstream (*.bit)|*.bit" & "|" & "All files (*.*)|*.*"
                If SaveMe.ShowDialog = DialogResult.OK Then
                    Utilities.FileIO.WriteBytes(fuse_data, SaveMe.FileName)
                    MainApp.SetStatus("Successfully saved bitstream file")
                End If
            Else
                MsgBox("Unable to read fuse data from device", MsgBoxStyle.Critical, "Error!")
            End If
        Catch ex As Exception
            MainApp.SetStatus("Error while trying to save bitstream file to disk")
        Finally
            DisableControls(True)
        End Try
    End Sub

    Private Sub cmdEraseFuses_Click(sender As Object, e As EventArgs) Handles cmdEraseDevice.Click
        DisableControls(False)
        MainApp.SetStatus("GAL Programmer: sending erase command...")
        Dim result = My_GAL_IF.EraseDevice()
        Dim result_msg As String
        If result Then
            result_msg = "GAL Programmer: successfully sent erase fuses command"
        Else
            result_msg = "GAL Programmer: error sending erase command"
        End If
        MainApp.SetStatus(result_msg)
        DisableControls(True)
    End Sub

    Private Sub cmdJED_Program_Click(sender As Object, e As EventArgs) Handles cmdJED_Program.Click
        DisableControls(False)
        Try
            Dim OpenMe As New OpenFileDialog
            OpenMe.AddExtension = True
            OpenMe.InitialDirectory = DefaultLocation
            OpenMe.Title = "Selected bitstream file to program"
            OpenMe.CheckPathExists = True
            OpenMe.Filter = "JEDEC File (*.jed)|*.jed" & "|" & "All files (*.*)|*.*"
            If (OpenMe.ShowDialog = DialogResult.OK) Then
                Dim jed_file() As Byte = Utilities.FileIO.ReadBytes(OpenMe.FileName)
                Dim jed_tool As New FileFormat_JED(jed_file)
                If Not jed_tool.FileChecksumValid Then
                    MainApp.SetStatus("GAL Programmer: JED file corrupt or invalid")
                    DisableControls(True)
                    Exit Sub
                End If
                Dim atf750c As New ATF750C_Device
                Dim result = atf750c.LoadJedecFuses(jed_tool.FuseData) 'Parses the JEDEC bits into the correct locations
                If result Then
                    Dim bit_data() As Byte = atf750c.GenerateBitFile()
                    If (bit_data.Length = My_GAL_IF.DeviceSize) Then
                        Dim t As New Threading.Thread(AddressOf ProgramTd)
                        t.Name = "tdCpldProg"
                        t.Start(bit_data)
                    Else 'Error 
                        MainApp.SetStatus("GAL Programmer: size of the bitstream does not match device")
                        Dim msg = String.Format("Selected file must be {0} bytes to match the number of fuses", My_GAL_IF.DeviceSize)
                        MsgBox(msg, MsgBoxStyle.Critical, "Error")
                        DisableControls(True)
                    End If
                Else
                    MainApp.SetStatus("GAL Programmer: unable to load and prase JEDEC bits")
                    Dim msg = String.Format("Invalid JEDEC file or parse error", My_GAL_IF.DeviceSize)
                    MsgBox(msg, MsgBoxStyle.Critical, "Error")
                    DisableControls(True)
                End If
            Else
                DisableControls(True)
            End If
        Catch ex As Exception
        Finally
        End Try
    End Sub

    Private Sub DisableControls(is_disabled As Boolean)
        If Me.InvokeRequired Then
            Me.Invoke(Sub() DisableControls(is_disabled))
        Else
            gbDetect.Enabled = is_disabled
            gbBitstream.Enabled = is_disabled
            gbJED.Enabled = is_disabled
            cmdEraseDevice.Enabled = is_disabled
            cmdSecure.Enabled = is_disabled
        End If
    End Sub

    Private Sub cmdSecure_Click(sender As Object, e As EventArgs) Handles cmdSecure.Click
        Dim result = My_GAL_IF.SecureDevice()
        If result Then
            MainApp.SetStatus("Successfully secured device (read-back disabled)")
        Else
            MainApp.SetStatus("Error sending secure command")
        End If
    End Sub

    Private Sub cmdBitstreamVerify_Click(sender As Object, e As EventArgs) Handles cmdBitstreamVerify.Click
        DisableControls(False)
        Try
            Dim OpenMe As New OpenFileDialog
            OpenMe.AddExtension = True
            OpenMe.InitialDirectory = DefaultLocation
            OpenMe.Title = "Selected bitstream file to program"
            OpenMe.CheckPathExists = True
            OpenMe.Filter = "CPLD Bitstream (*.bit)|*.bit" & "|" & "JEDEC File (*.jed)|*.jed"
            If (OpenMe.ShowDialog = DialogResult.OK) Then
                Dim finfo As New IO.FileInfo(OpenMe.FileName)
                Dim bit_data() As Byte = Nothing
                If finfo.Extension.ToUpper.Equals(".JED") Then
                    Dim jed_file() As Byte = Utilities.FileIO.ReadBytes(OpenMe.FileName)
                    Dim jed_tool As New FileFormat_JED(jed_file)
                    If Not jed_tool.FileChecksumValid Then
                        MainApp.SetStatus("GAL Programmer: JED file corrupt or invalid")
                        Exit Sub
                    End If
                    Dim atf750c As New ATF750C_Device
                    Dim result = atf750c.LoadJedecFuses(jed_tool.FuseData) 'Parses the JEDEC bits into the correct locations
                    If result Then
                        bit_data = atf750c.GenerateBitFile()
                    Else
                        MainApp.SetStatus("GAL Programmer: JED file corrupt or invalid")
                        Exit Sub
                    End If
                ElseIf finfo.Extension.ToUpper.Equals(".BIT") Then
                    bit_data = Utilities.FileIO.ReadBytes(OpenMe.FileName)
                Else
                    MainApp.SetStatus("GAL Programmer: JEDEC or BIT file not selected")
                End If
                If (bit_data.Length = My_GAL_IF.DeviceSize) Then
                    MainApp.SetStatus("Reading bitstream from logic device")
                    Dim fuse_data() As Byte = My_GAL_IF.ReadData(0, 0)
                    If fuse_data Is Nothing Then
                        MainApp.SetStatus("GAL Programmer: failed to read bitstream from CPLD")
                    ElseIf (bit_data.Length = fuse_data.Length) Then
                        Dim match_fail As Boolean = False
                        For i = 0 To bit_data.Length - 1
                            If Not bit_data(i) = fuse_data(i) Then
                                match_fail = True : Exit For
                            End If
                        Next
                        If match_fail Then
                            MainApp.SetStatus("GAL Programmer: verification failed!")
                        Else
                            MainApp.SetStatus("GAL Programmer: verification successful")
                        End If
                    Else
                        MainApp.SetStatus("GAL Programmer: error while reading data from device")
                        Exit Sub
                    End If
                Else 'Error
                    MainApp.SetStatus("GAL Programmer: size of the bitstream does not match device")
                    Dim msg = String.Format("Selected file must be {0} bytes to match the number of fuses", My_GAL_IF.DeviceSize)
                    MsgBox(msg, MsgBoxStyle.Critical, "Error")
                End If
            End If
        Catch ex As Exception
        Finally
            DisableControls(True)
        End Try
    End Sub

End Class
