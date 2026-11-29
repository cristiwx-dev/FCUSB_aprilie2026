'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK

Public Class FileFormat_JED
    Public ReadOnly Property FileChecksumValid As Boolean = False
    Public ReadOnly Property FuseChecksumValid As Boolean = False
    Public ReadOnly Property PinCount As Integer = 0
    Public ReadOnly Property FuseCount As Integer = 0
    Public ReadOnly Property TestVectorCount As Integer = 0

    Private Property JedSecrutity As JED_Security
    Private Property JedDefaultFuse As JED_FuseDefaultState

    Public FuseData() As Boolean = Nothing

    'JESD3-C Compliant
    Sub New(jed_data() As Byte)
        Dim jed_file = JED_ParseFileToContent(jed_data)
        Me.FileChecksumValid = JED_ProcessChecksum(jed_file)
        If Not Me.FileChecksumValid Then Exit Sub
        Dim jed_commands() = JED_ExtractCommands(jed_data, jed_file)
        Dim jed_fuse_list As New List(Of JED_FuseEntry)
        Dim fuse_crc As String = ""
        For Each sub_cmd In jed_commands
            If sub_cmd.StartsWith("QP") Then
                Me.PinCount = CInt(sub_cmd.Substring(2))
            ElseIf sub_cmd.StartsWith("QF") Then
                Me.FuseCount = CInt(sub_cmd.Substring(2))
            ElseIf sub_cmd.StartsWith("QV") Then
                Me.TestVectorCount = CInt(sub_cmd.Substring(2))
            ElseIf sub_cmd.StartsWith("G") Then
                Me.JedSecrutity = DirectCast(CByte(CInt(sub_cmd.Substring(1))), JED_Security)
            ElseIf sub_cmd.StartsWith("F") Then
                Me.JedDefaultFuse = DirectCast(CByte(CInt(sub_cmd.Substring(1))), JED_FuseDefaultState)
            ElseIf sub_cmd.StartsWith("L") Then
                Dim parts() = sub_cmd.Substring(1).Split(" "c)
                Dim n As JED_FuseEntry
                n.Address = CInt(parts(0))
                n.FuseState = parts(1).Select(Function(c) c = "1"c).ToArray()
                jed_fuse_list.Add(n)
            ElseIf sub_cmd.StartsWith("E") Then 'Electrical fuse data
                sub_cmd.Substring(1)
            ElseIf sub_cmd.StartsWith("U") Then 'User data
                sub_cmd.Substring(1)
            ElseIf sub_cmd.StartsWith("J") Then 'Device identification
                sub_cmd.Substring(1)
            ElseIf sub_cmd.StartsWith("C") Then
                fuse_crc = sub_cmd.Substring(1) '"3CE8"
            ElseIf sub_cmd.StartsWith("P") Then 'Pin Sequence
                sub_cmd.Substring(1)
            ElseIf sub_cmd.StartsWith("V") Then
                sub_cmd.Substring(1) 'Vector test list
            End If
        Next
        JED_ProcessFuses(jed_fuse_list.ToArray())
        Dim fuse_crc_actual = JED_CalculateFuseChecksum()
        If String.IsNullOrEmpty(fuse_crc) Then
            Me.FileChecksumValid = True
        Else
            If (fuse_crc_actual = CUShort(Utilities.HexToInt(fuse_crc) And &HFFFF)) Then
                Me.FuseChecksumValid = True
            End If
        End If
        If Me.FuseChecksumValid Then
            JED_ProcessIntoRowData()
        End If
    End Sub

    Public Function GetRowData(row As Integer) As Byte()
        For Each rd In Me.MyFuses
            If rd.RowIndex = row Then Return rd.Fuses
        Next
        Return Nothing
    End Function

    Private Sub JED_ProcessIntoRowData()
        Me.MyFuses = New List(Of FuseData_EntireRow)
        For row_ind = 0 To 83
            Dim fuse_bits(170) As Byte
            For col_ind = 0 To 170 '171 fuses per row
                Dim blown = Me.FuseData((col_ind * 84) + row_ind)
                fuse_bits(col_ind) = CByte(IIf(blown, 1, 0))
            Next
            Me.MyFuses.Add(New FuseData_EntireRow(row_ind) With {.Fuses = fuse_bits})
        Next
    End Sub

    Private MyFuses As List(Of FuseData_EntireRow)

    Private Class FuseData_EntireRow
        Public ReadOnly Property RowIndex As Integer '0 to 83
        Public Fuses() As Byte

        Sub New(row As Integer)
            Me.RowIndex = row
            ReDim Fuses(170) '171 fuses per row
        End Sub

    End Class

    Private Function JED_ProcessFuses(jed_fuses() As JED_FuseEntry) As Boolean
        If jed_fuses Is Nothing OrElse jed_fuses.Length = 0 Then Return False
        'Prefill all of the fuse data
        Dim all_fuses(Me.FuseCount - 1) As Boolean 'Default will be all false
        If (JedDefaultFuse = JED_FuseDefaultState.RestAre_1) Then 'We need to change to true
            all_fuses = Enumerable.Repeat(True, all_fuses.Length).ToArray()
        End If
        For Each jed_fuse In jed_fuses
            Dim bits As Integer = jed_fuse.FuseState.Length
            Dim fuse_addr = jed_fuse.Address
            For i = 0 To bits - 1
                all_fuses(fuse_addr + i) = jed_fuse.FuseState(i)
            Next
        Next
        Me.FuseData = all_fuses
        Return True
    End Function

    Private Function JED_CalculateFuseChecksum() As UInt16
        Dim fuse_crc_sum As Integer = 0
        Dim bits_left = FuseCount
        Dim ptr As Integer = 0
        Do While (bits_left > 0)
            Dim bit_cnt As Integer = CInt(IIf(bits_left > 8, 8, bits_left))
            Dim word_sum As Integer = 0
            For i = 0 To bit_cnt - 1
                Dim s As Integer = CInt(IIf(Me.FuseData(ptr), 1, 0))
                word_sum = word_sum Or s << i
                ptr += 1
            Next
            fuse_crc_sum += word_sum
            bits_left -= bit_cnt
        Loop
        Return CUShort(fuse_crc_sum And &HFFFF)
    End Function

    Private Function JED_ParseFileToContent(jed_data() As Byte) As JED_Content
        Dim j_content As JED_Content
        j_content.header_comments = Nothing
        j_content.stx_index = -1
        j_content.etx_index = -1
        Dim ChecksumChar As String = ""
        Dim content_crc As Long = 0
        For i = 0 To (jed_data.Length - 1)
            If (j_content.stx_index = -1 AndAlso (jed_data(i) = 2)) Then
                j_content.stx_index = i
                content_crc += jed_data(i)
            ElseIf (j_content.etx_index = -1 AndAlso (jed_data(i) = 3)) Then
                j_content.etx_index = i
                content_crc += jed_data(i)
            ElseIf (j_content.etx_index > -1) Then
                ChecksumChar &= Chr(jed_data(i))
            ElseIf (j_content.stx_index > -1) Then
                content_crc += jed_data(i)
            End If
        Next
        j_content.checksum = ChecksumChar
        j_content.crc_actual = CUShort(content_crc And &HFFFF)
        Return j_content
    End Function

    Private Function JED_ProcessChecksum(j_content As JED_Content) As Boolean
        If (j_content.stx_index = -1) Or (j_content.etx_index = -1) Then Return False
        If (Not String.IsNullOrEmpty(j_content.checksum)) Then
            If j_content.checksum.Equals("0000") Then
                Return True
            ElseIf (j_content.crc_actual = Utilities.HexToInt(j_content.checksum)) Then
                Return True
            Else
                Return False 'Checksum failed!
            End If
        End If
        Return True 'Checksum not supported
    End Function

    Private Function JED_ExtractCommands(jed_data() As Byte, jed_file As JED_Content) As String()
        Dim header_to_index As Integer = -1
        Dim header_data() As Byte = Nothing
        Dim next_ind As Integer = -1
        Dim command_list As New List(Of String)
        For i = (jed_file.stx_index + 1) To (jed_file.etx_index - 1)
            If (jed_data(i) = Asc("*")) AndAlso (header_to_index = -1) Then
                header_to_index = i - 1
                ReDim header_data(i - (jed_file.stx_index + 1) - 1)
                Array.Copy(jed_data, jed_file.stx_index + 1, header_data, 0, header_data.Length)
                next_ind = i
            ElseIf (jed_data(i) = Asc("*")) Then
                Dim cmd_data(i - (next_ind + 1) - 1) As Byte
                Array.Copy(jed_data, next_ind + 1, cmd_data, 0, cmd_data.Length)
                next_ind = i
                Dim cmd_str = Utilities.Bytes.ToChrString(cmd_data)
                If cmd_str.EndsWith(vbCrLf) Then cmd_str = cmd_str.Substring(0, cmd_str.Length - 2)
                command_list.Add(cmd_str.Replace(vbCrLf, "").Trim())
            End If
        Next
        If command_list.Count = 0 Then Return Nothing
        Return command_list.ToArray()
    End Function

    Private Structure JED_Content
        Dim header_comments() As String
        Dim stx_index As Integer
        Dim etx_index As Integer
        Dim checksum As String
        Dim crc_actual As UInt16
    End Structure

    Private Enum JED_Security As Byte
        DontProgram = 0
        Program = 1
    End Enum

    Private Enum JED_FuseDefaultState As Byte
        RestAre_0 'not listed fuses are set to 0
        RestAre_1 'not listed fuses are set to 1
    End Enum

    Public Structure JED_FuseEntry
        Dim Address As Integer
        Dim FuseState() As Boolean

        Public Overrides Function ToString() As String
            Dim bool_str = String.Join("", FuseState.Select(Function(c) If(c, "1", "0")).ToArray())
            Return Address.ToString("X").PadLeft(4, "0"c) & ": " & bool_str
        End Function

    End Structure

    Public Function ToBytes() As Byte()
        Dim data_size As Integer = CInt(Math.Ceiling(FuseData.Length / 8))
        Dim total_bytes(data_size - 1) As Byte
        Dim bit_counter As Integer = 0
        Dim ptr As Integer = 0
        For Each bit In Me.FuseData
            If bit Then
                total_bytes(ptr) = CByte(total_bytes(ptr) Or (1 << bit_counter))
            End If
            bit_counter += 1
            If bit_counter = 8 Then
                bit_counter = 0
                ptr += 1
            End If
        Next
        Return total_bytes
    End Function

    Public Function ToTextFile(Optional only_active_rows As Boolean = False) As String()
        Dim jed_text As New List(Of String)
        Dim fuses_per_row As Integer = 171
        Dim row_counter As Integer = 0
        Dim bits_left As Integer = 14504
        Dim bit_line_counter As Integer = 0 '171
        Dim fuse_index As Integer = 0
        While (bits_left > 0)
            Dim range = "[" & fuse_index.ToString.PadLeft(5, "0"c) & "-" & (fuse_index + fuses_per_row - 1).ToString.PadLeft(5, "0"c) & "]"
            Dim line_header = "ROW " & row_counter.ToString.PadLeft(2, "0"c) & " " & range
            Dim bit_line(fuses_per_row - 1) As Char
            Dim one_blown_fuse As Boolean = False
            For x = 0 To fuses_per_row - 1 '171 bits total
                Dim bit = Me.FuseData(fuse_index + x)
                If bit Then one_blown_fuse = True
                bit_line(x) = CChar(IIf(bit, "1"c, "0"c))
                bits_left -= 1
                If bits_left = 0 Then Exit For
            Next
            If (Not only_active_rows) Or one_blown_fuse Then
                jed_text.Add(line_header & " " & (New String(bit_line)).Replace(vbNullChar, "").Trim())
            End If
            fuse_index += fuses_per_row
            row_counter += 1
        End While
        Return jed_text.ToArray()
    End Function

    Public Function ToRowTextFile() As String()
        Dim jed_text As New List(Of String)
        Dim fuses_per_row As Integer = 171
        Dim gal_rows As Integer = 84
        Dim fuses(14363) As Integer
        For row = 0 To gal_rows - 1
            Dim row_fuses(fuses_per_row - 1) As Integer
            For y = 0 To fuses_per_row - 1
                Dim fuse_value = Me.FuseData((y * gal_rows) + row)
                row_fuses(y) = CInt(IIf(fuse_value, 1, 0))
            Next
            Dim line_header = "ROW " & row.ToString.PadLeft(2, "0"c)
            jed_text.Add(line_header & ": " & String.Join("", row_fuses))
        Next
        Return jed_text.ToArray()
    End Function

End Class
