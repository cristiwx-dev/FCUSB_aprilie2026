Public Class Skyworks_Si514
    Public My_I2C_IF As I2C_Programmer = Nothing

    Private Sub Skyworks_Si514_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        txtFrequency.Text = "1000000"
        UpdateHerzLabel()
        cmdProgramFreq.Focus()
    End Sub

    Private Sub TrackFreq_Scroll(sender As Object, e As EventArgs) Handles TrackFreq.Scroll
        txtFrequency.Text = (TrackFreq.Value * 100000).ToString
        UpdateHerzLabel()
    End Sub

    Private Sub cmdProgramFreq_Click(sender As Object, e As EventArgs) Handles cmdProgramFreq.Click
        If Me.My_I2C_IF Is Nothing Then Exit Sub
        Dim new_freq As UInt32 = CUInt(txtFrequency.Text)
        Dim operation_1, operation_2, operation_3 As Boolean
        operation_1 = Me.My_I2C_IF.SI514_TurnOff()
        If operation_1 Then
            operation_2 = Me.My_I2C_IF.SI514_SetFrequency(new_freq)
            If operation_2 Then
                operation_3 = Me.My_I2C_IF.SI514_TurnOn()
            End If
        End If
        If (Not operation_1) Or (Not operation_2) Or (Not operation_3) Then
            MainApp.SetStatus("Error: failed to write device registers")
        Else
            Dim hertz = CUInt(txtFrequency.Text)
            Dim megahertz As Single = CSng(hertz / 1000000)
            If (megahertz < 1) Then
                Dim kilohertz = megahertz * 1000
                MainApp.SetStatus(String.Format("Success: new frequence set to {0} kHz", kilohertz.ToString("#")))
            Else
                MainApp.SetStatus(String.Format("Success: new frequence set to {0} MHz", megahertz.ToString("#.0")))
            End If
        End If
    End Sub

    Private Sub txtFrequency_TextChanged(sender As Object, e As EventArgs) Handles txtFrequency.TextChanged
        Try
            TrackFreq.Value = CInt(CUInt(txtFrequency.Text) \ 100000)
            UpdateHerzLabel()
        Catch ex As Exception
        End Try
    End Sub

    Private Sub UpdateHerzLabel()
        Dim hertz = CUInt(txtFrequency.Text)
        Dim megahertz As Single = CSng(hertz / 1000000)
        If (megahertz < 1) Then
            Dim kilohertz = megahertz * 1000
            lblHertz.Text = String.Format("Hz ({0} kHz)", kilohertz.ToString("#"))
        Else
            lblHertz.Text = String.Format("Hz ({0} MHz)", megahertz.ToString("#.0"))
        End If
    End Sub

End Class
