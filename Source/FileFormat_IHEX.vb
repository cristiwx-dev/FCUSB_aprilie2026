' Updated on 12/31/2025
' Fixed issue when converting hex to bin for segmented files

Namespace IHEX

    Friend Enum FIELD_TYPE As Byte
        Data = 0
        EndOfFile = 1
        ExtSegmentAddr = 2
        StartSegmentAddr = 3
        ExtLinearAddr = 4
        StartLinearAddr = 5
    End Enum

    Friend Class IRECORD
        Public ReadOnly Property IsValid As Boolean
        Public ReadOnly Property RecordField As FIELD_TYPE
        Public ReadOnly Property Address As UInt16

        Public Data() As Byte = Nothing

        Sub New(line As String)
            If Not line.StartsWith(":") Then Exit Sub
            Dim line_data() As Byte = Utilities.Bytes.FromHexString(line.Substring(1))
            Dim byte_count As Integer = line_data(0)
            Me.Address = (CUShort(line_data(1)) << 8) Or CUShort(line_data(2))
            Me.RecordField = CType(line_data(3), FIELD_TYPE)
            If (byte_count > 0) Then
                ReDim Data(byte_count - 1)
                Array.Copy(line_data, 4, Me.Data, 0, byte_count)
            End If
            Dim check_sum As Byte = line_data(4 + byte_count)
            Dim new_crc As UInt32
            For i = 0 To line_data.Length - 2
                new_crc += line_data(i)
            Next
            If check_sum = CByte(((new_crc Xor 255) + 1) And 255) Then
                Me.IsValid = True
            End If
        End Sub

        Sub New(record As FIELD_TYPE, addr As UInt16, data() As Byte)
            Me.RecordField = record
            Me.Address = addr
            Me.Data = data
            Me.IsValid = True
        End Sub

        Public Overrides Function ToString() As String
            Dim line_out As New Text.StringBuilder(":", 80)
            Dim data_len As Integer = 0
            If Data IsNot Nothing Then data_len = Data.Length
            Dim crc As UInt32 = CUInt(Me.RecordField) + CUInt(data_len) + CUInt(Address >> 8) + CUInt(Address And 255)
            If Data IsNot Nothing Then
                For i = 0 To Data.Length - 1
                    crc += Data(i)
                Next
            End If
            crc = ((crc Xor 255UI) + 1UI)
            line_out.Append(Hex(data_len And 255).PadLeft(2, "0"c))
            line_out.Append(Hex(Address).PadLeft(4, "0"c))
            line_out.Append(Hex(Me.RecordField).PadLeft(2, "0"c))
            If Data IsNot Nothing Then
                Dim s As String = Utilities.Bytes.ToHexString(Data)
                line_out.Append(s)
            End If
            line_out.Append(Hex(crc And 255).PadLeft(2, "0"c))
            Return line_out.ToString()
        End Function

    End Class

    Friend Structure IDATAREC32
        Public ADDR_START As UInt32
        Public ADDR_END As UInt32
        Public Data() As Byte

        Public Overrides Function ToString() As String
            Return "[0x" & ADDR_START.ToString("X") & "-0x" & ADDR_END.ToString("X") & "] " & Utilities.Bytes.ToHexString(Me.Data)
        End Function

    End Structure

    Public Class StreamReader : Inherits IO.Stream
        Public ReadOnly Property IsValid As Boolean
        Public ReadOnly Property StartingAddress As Integer 'Lowest address this file has records for
        Public Property EraseBuffer As Boolean = False 'If true, buffer will be set to 0xFF

        Private m_local_steam As IO.StreamReader
        Private m_record_size As Integer = 0
        Private m_total_size As Integer = 0
        Private m_records_only As Boolean = False

        Private STREAM_POS As Integer = 0

        Private MyDataRecords() As IDATAREC32 = Nothing

        Sub New(file_stream As IO.StreamReader)
            m_local_steam = file_stream
            Dim segment_addr As Integer = 0
            Dim base_addr As Integer = 0
            Dim RecordList As New List(Of IDATAREC32)
            Do While Not file_stream.EndOfStream
                Dim i_rec As New IRECORD(file_stream.ReadLine())
                If (Not i_rec.IsValid) Then Exit Sub
                If (i_rec.RecordField = FIELD_TYPE.EndOfFile) Then Exit Do
                If (i_rec.RecordField = FIELD_TYPE.ExtSegmentAddr) Then
                    segment_addr = ((CInt(i_rec.Data(0)) << 8) Or CInt(i_rec.Data(1))) * 16
                ElseIf (i_rec.RecordField = FIELD_TYPE.ExtLinearAddr) Then
                    base_addr = (CInt(i_rec.Data(0)) << 24) Or (CInt(i_rec.Data(1)) << 16)
                ElseIf (i_rec.RecordField = FIELD_TYPE.Data) Then
                    Dim d As IDATAREC32
                    d.ADDR_START = CUInt(CUInt(i_rec.Address) + segment_addr + base_addr)
                    d.ADDR_END = CUInt(d.ADDR_START + i_rec.Data.Length - 1)
                    d.Data = i_rec.Data
                    RecordList.Add(d)
                End If
            Loop
            If (RecordList.Count = 0) Then Exit Sub
            Me.MyDataRecords = RecordList.OrderBy(Function(r) r.ADDR_START).ToArray()
            Me.StartingAddress = CInt(MyDataRecords(0).ADDR_START)
            For Each record In MyDataRecords
                m_record_size += (record.Data.Length)
            Next
            Me.m_total_size = CInt(MyDataRecords(MyDataRecords.Length - 1).ADDR_END + 1)
            Me.IsValid = True
        End Sub

        Public Property RecordsOnly As Boolean
            Get
                Return m_records_only
            End Get
            Set(value As Boolean)
                m_records_only = value
                If m_records_only Then
                    Me.STREAM_POS = StartingAddress 'Position set to the first address in the lowest record
                End If
            End Set
        End Property

        Public Overrides ReadOnly Property CanRead As Boolean
            Get
                Return Me.IsValid
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property Length As Long
            Get
                If RecordsOnly Then
                    Return Me.m_record_size
                Else
                    Return Me.m_total_size
                End If
            End Get
        End Property

        Public Overrides Property Position As Long
            Get
                Return Me.STREAM_POS
            End Get
            Set(value As Long)
                Me.STREAM_POS = cint(value)
            End Set
        End Property

        Public Overrides Sub Flush()

        End Sub

        Public Overrides Function Seek(offset As Long, origin As IO.SeekOrigin) As Long
            Throw New NotImplementedException()
        End Function

        Public Overrides Sub SetLength(value As Long)
            Throw New NotImplementedException()
        End Sub

        Public Overrides Sub Write(buffer() As Byte, offset As Integer, count As Integer)
            Throw New NotImplementedException()
        End Sub

        Public Overrides Function Read(buffer_out() As Byte, offset As Integer, count As Integer) As Integer
            If buffer_out Is Nothing Then Throw New ArgumentNullException
            If (offset + count > buffer_out.Length) Then Throw New ArgumentException
            If (offset < 0 OrElse count < 0) Then Throw New ArgumentOutOfRangeException
            If Me.EraseBuffer Then
                For x = offset To (offset + count) - 1
                    buffer_out(x) = &HFF
                Next
            End If
            If Me.RecordsOnly Then
                Return Read_Records(buffer_out, offset, count)
            Else
                Return Read_Continuous(buffer_out, offset, count)
            End If
        End Function

        Private Function Read_Records(buffer_out() As Byte, offset As Integer, count As Integer) As Integer
            Dim start_record As Integer = GetRecordWithPosition(Me.STREAM_POS)
            If start_record = -1 Then Return 0
            Dim BytesLeft As Integer = count
            Dim first_record As Boolean = True
            Dim total_data_read = 0
            For x = start_record To MyDataRecords.Count - 1
                If (Me.STREAM_POS = MyDataRecords(x).ADDR_START Or first_record) Then
                    first_record = False
                    If Not (Me.STREAM_POS >= MyDataRecords(x).ADDR_START AndAlso Me.STREAM_POS <= MyDataRecords(x).ADDR_END) Then
                        Me.STREAM_POS = CInt(MyDataRecords(x).ADDR_START)
                    End If
                    Dim bytes_in_record As Integer = MyDataRecords(x).Data.Length - (Me.STREAM_POS - CInt(MyDataRecords(x).ADDR_START))
                    Dim record_left As Integer = Math.Min(BytesLeft, bytes_in_record)
                    Dim record_offset As Integer = (Me.STREAM_POS - CInt(MyDataRecords(x).ADDR_START))
                    Array.Copy(MyDataRecords(x).Data, record_offset, buffer_out, total_data_read + offset, record_left)
                    Me.STREAM_POS = CInt(MyDataRecords(x).ADDR_END + 1)
                    total_data_read += record_left
                    BytesLeft -= record_left
                Else 'Done collecting data
                    BytesLeft = 0
                End If
                If (BytesLeft = 0) Then
                    Return total_data_read 'Total number of bytes read
                End If
            Next
            Throw New ArgumentException
        End Function

        Private Function Read_Continuous(buffer_out() As Byte, offset As Integer, count As Integer) As Integer
            Dim ptr As Integer = Me.STREAM_POS 'Start of our address to read from
            Dim startPtr As Integer = ptr
            Dim BytesLeft As Integer = count
            For x = 0 To MyDataRecords.Count - 1
                If (Not (ptr >= MyDataRecords(x).ADDR_START AndAlso ptr <= MyDataRecords(x).ADDR_END)) Then
                    BytesLeft -= (CInt(MyDataRecords(x).ADDR_START) - ptr)
                    ptr = CInt(MyDataRecords(x).ADDR_START)
                End If
                Dim bytes_in_record As Integer = MyDataRecords(x).Data.Length
                Dim record_offset As Integer = (ptr - CInt(MyDataRecords(x).ADDR_START))
                Dim record_left As Integer = Math.Min(BytesLeft, (bytes_in_record - record_offset))
                Array.Copy(MyDataRecords(x).Data, record_offset, buffer_out, (ptr - startPtr) + offset, record_left)
                ptr += record_left
                BytesLeft -= record_left
                If (BytesLeft = 0) Then Exit For 'No need to look for at other records
            Next
            Me.STREAM_POS += count
            Return count
        End Function

        Private Function GetRecordWithPosition(rec_addr As Integer) As Integer
            Dim index_low As Integer = 0
            Dim index_high As Integer = MyDataRecords.Length ' exclusive
            While index_low < index_high
                Dim middle_index As Integer = index_low + ((index_high - index_low) \ 2)
                If MyDataRecords(middle_index).ADDR_START <= rec_addr Then
                    index_low = middle_index + 1
                Else
                    index_high = middle_index
                End If
            End While
            Dim candidate As Integer = index_low - 1
            If candidate >= 0 Then
                Dim r = MyDataRecords(candidate)
                If rec_addr >= r.ADDR_START AndAlso rec_addr <= r.ADDR_END Then
                    Return candidate ' contained
                End If
            End If
            Return index_low  ' can be 0..MyDataRecords.Length
        End Function

        Public Overrides Sub Close()
            m_local_steam.Close()
        End Sub

        Public Function EndOfStream() As Boolean
            If Me.RecordsOnly Then
                Dim last_record = MyDataRecords.Last
                Return (Me.STREAM_POS = last_record.ADDR_END + 1)
            Else
                Return (Me.STREAM_POS = Me.Length)
            End If
        End Function

    End Class

    Public Class StreamWriter
        Inherits IO.Stream
        Public Property BytesPerLine As Integer = 32

        Private output_stream As IO.StreamWriter
        Private DataAddress As UInt32 = 0

        Sub New(file_stream As IO.StreamWriter)
            Me.output_stream = file_stream
        End Sub

        Public Overrides ReadOnly Property CanRead As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanSeek As Boolean
            Get
                Return False
            End Get
        End Property

        Public Overrides ReadOnly Property CanWrite As Boolean
            Get
                Return True
            End Get
        End Property

        Public Overrides ReadOnly Property Length As Long
            Get
                Throw New NotImplementedException()
            End Get
        End Property

        Public Overrides Property Position As Long
            Get
                Throw New NotImplementedException()
            End Get
            Set(value As Long)
                Throw New NotImplementedException()
            End Set
        End Property

        Public Overrides Sub Flush()
            output_stream.Flush()
        End Sub

        Public Overrides Sub SetLength(value As Long)
            Throw New NotImplementedException()
        End Sub

        Public Property USE_LINEAR_ADDR As Boolean = False 'Use Segment or Linear addressing scheme; segment is limited to 1MB

        Public Overrides Sub Write(buffer() As Byte, offset As Integer, count As Integer)
            Dim buffer_ptr As Integer = 0
            Dim bytes_left As Integer = count
            Do While (bytes_left > 0)
                Dim packet_size As Integer = CInt(IIf(bytes_left > BytesPerLine, BytesPerLine, bytes_left))
                Dim data(packet_size - 1) As Byte
                Array.Copy(buffer, buffer_ptr, data, 0, packet_size)
                Me.output_stream.WriteLine((New IRECORD(FIELD_TYPE.Data, CUShort(Me.DataAddress And &HFFFF), data)).ToString())
                buffer_ptr += packet_size
                Dim upper16 As UInt16 = CUShort(Me.DataAddress >> 16)
                Me.DataAddress += CUInt(packet_size)
                Dim current16 As UInt16 = CUShort(Me.DataAddress >> 16)
                bytes_left -= packet_size
                If ((Not current16 = upper16) AndAlso (Not bytes_left = 0)) Then
                    If Me.USE_LINEAR_ADDR Then
                        Dim upper() As Byte = {CByte((current16 >> 8) And 255), CByte(current16 And 255)} 'Big-endian
                        Me.output_stream.WriteLine((New IRECORD(FIELD_TYPE.ExtLinearAddr, 0, upper)).ToString())
                    Else
                        Dim ExtAddr As Integer = CInt((Me.DataAddress / 16))
                        Dim seg_data() As Byte = {CByte((ExtAddr >> 8) And 255), CByte(ExtAddr And 255)}
                        Me.output_stream.WriteLine((New IRECORD(FIELD_TYPE.ExtSegmentAddr, 0, seg_data)).ToString())
                    End If
                End If
            Loop
        End Sub

        Public Overrides Function Seek(offset As Long, origin As IO.SeekOrigin) As Long
            Throw New NotImplementedException()
        End Function

        Public Overrides Function Read(buffer() As Byte, offset As Integer, count As Integer) As Integer
            Throw New NotImplementedException()
        End Function

        Public Overrides Sub Close()
            Me.output_stream.WriteLine((New IRECORD(FIELD_TYPE.EndOfFile, 0, Nothing)).ToString())
            Me.Flush()
            output_stream.Close()
        End Sub

    End Class

End Namespace
