Public Module LicenseSystem
    Public MyLicenseInfo As LicenseData

    Public Function LicenseStatus() As LicenseStatusEnum
        If MyLicenseInfo.LICENSED_TO.Equals("") Then
            Return LicenseStatusEnum.NotLicensed
        End If
        Dim correct_crc = License_GenerateCRC(MyLicenseInfo).ToUpper
        If MyLicenseInfo.LICENSE_CRC.ToUpper.Equals(correct_crc) Then
            If (MyLicenseInfo.LICENSE_EXP.Date.Year = 1) Then
                Return LicenseStatusEnum.LicensedValid
            ElseIf Date.Compare(DateTime.Now, MyLicenseInfo.LICENSE_EXP.Date) < 0 Then
                Return LicenseStatusEnum.LicensedValid
            Else
                Return LicenseStatusEnum.LicenseExpired
            End If
        Else
            Return LicenseStatusEnum.NotLicensed
        End If
    End Function

    Public Sub LicenseSystem_Init(key As String, licensed_to As String, exp As Date, crc As String)
        MyLicenseInfo.LICENSED_TO = licensed_to
        MyLicenseInfo.LICENSE_KEY = key
        MyLicenseInfo.LICENSE_EXP = exp
        MyLicenseInfo.LICENSE_CRC = crc
        If LicenseStatus() = LicenseStatusEnum.LicenseExpired Then
            If LicenseStatus() = LicenseStatusEnum.LicenseExpired Then
                Dim msg As String = "The license for this software has expired, please consider "
                msg &= "renewing your license. If you need assistance, email license@embeddedcomputers.net" & vbCrLf
                msg &= "Thank you"
                MsgBox(msg, vbInformation, "Commercial License")
            End If
        End If
        If (LicenseStatus() = LicenseStatusEnum.LicensedValid) Then
            FCUSB_IF.MySettings.ECC_FEATURE_ENABLED = True
        Else
            FCUSB_IF.MySettings.ECC_FEATURE_ENABLED = False
        End If
    End Sub

    Public Function License_LoadKey(key As String) As Boolean
        Dim w() As Byte = Utilities.DownloadFile("https://www.embeddedcomputers.net/licensing/index.php?key=" & key)
        If (w IsNot Nothing AndAlso w.Length > 0) Then
            Dim response As String = Utilities.Bytes.ToChrString(w).Replace(vbLf, "").Replace(vbCr, "")
            If (response.Equals("ERROR")) Then Return False
            Dim result() As String = response.Split(ChrW(9)) 'Split by tab
            Dim data_str As String = result(1)
            Dim LicensedDate As DateTime = New DateTime
            If Not data_str.Equals("01/01/0001") Then
                LicensedDate = DateTime.Parse(data_str)
            End If
            MyLicenseInfo.LICENSED_TO = result(0)
            MyLicenseInfo.LICENSE_KEY = key
            MyLicenseInfo.LICENSE_EXP = LicensedDate
            MyLicenseInfo.LICENSE_CRC = License_GenerateCRC({result(0), key, LicensedDate.ToLongDateString})
            Return True
        End If
        Return False
    End Function

    Private Function License_GenerateCRC(info As LicenseData) As String
        Return License_GenerateCRC({info.LICENSED_TO, info.LICENSE_KEY, info.LICENSE_EXP.ToLongDateString})
    End Function

    Private Function License_GenerateCRC(info() As String) As String
        Dim crc64 As Long = 548246
        For Each item In info
            Dim hash = info(0).GetHashCode()
            crc64 += Math.Abs(hash)
        Next
        Return crc64.ToString("X").Substring(0, 8).PadLeft(8, "0"c)
    End Function

    Public Structure LicenseData
        Dim LICENSE_KEY As String
        Dim LICENSED_TO As String
        Dim LICENSE_EXP As DateTime
        Dim LICENSE_CRC As String
    End Structure

    Public Enum LicenseStatusEnum
        NotLicensed
        LicensedValid
        LicenseExpired
    End Enum

End Module
