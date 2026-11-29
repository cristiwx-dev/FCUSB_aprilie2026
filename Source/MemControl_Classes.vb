Namespace MemControl

    Public Class CompareParams
        Public file_type As FileFilterIndex
        Public BaseOffset As Long = 0
        Public Count As Long = 0
        Public local_file As IO.FileInfo 'The physical file
        Public CompareData As IO.Stream
        Public DisableBox As Boolean 'Set to true to now show the compare box
    End Class

    Public Class CompareDifference
        Public SECTOR As UInt32 'Index of the sector
        Public BASR_ADR As Long = 0 'Start of the sector
        Public MISMATCH As UInt32 = 0 'Number of bytes that don't match in this sector
        Public FIRST_OFFSET As UInt32 ' The first offset where the data does not match
        Public BYTE_FILE As Byte 'This is the byte in the file
        Public BYTE_FLASH As Byte 'This is the byte in the flash
    End Class

    Public Enum FileFilterIndex
        Binary
        IntelHex
        SRecord
    End Enum

    Public Class XFER_Operation
        Public FileName As IO.FileInfo  'Contains the shortname of the file being opened or written to
        Public DataStream As IO.Stream
        Public Offset As Long
        Public Size As Long
        Public FileType As FileFilterIndex
    End Class


End Namespace
