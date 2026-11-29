'COPYRIGHT EMBEDDED COMPUTERS LLC 2026 - ALL RIGHTS RESERVED
'THIS SOFTWARE IS ONLY FOR USE WITH GENUINE FLASHCAT PRODUCTS
'CONTACT EMAIL: support@embeddedcomputers.net
'ANY USE OF THIS CODE MUST ADHERE TO THE LICENSE FILE INCLUDED WITH THIS SDK
'INFO: This is the main module that is loaded first.

Imports FlashcatUSB.ECC_LIB
Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.USB

Public Class WriteParameters
    Public Index As Integer = 0 'Used for multiple write operations
    Public Address As Long = 0 'flash address to write to
    Public BytesLeft As Long = 0 'Number of bytes to write from this stream
    Public BytesWritten As Long = 0 'Number of bytes we have written
    Public BytesTotal As Long = 0 'The total number of bytes to write
    Public Status As New MemoryDeviceInstance.StatusCallback 'Contains all the delegates (if connected)
    Public Timer As Stopwatch 'To monitor the transfer speed
    'Write Specific Parameters:
    Public DisableSectorErase As Boolean = False   'The user wants to disable any sector erase operation if required
    Public Verify As Boolean = True 'True if we want to read back the data
    Public AbortOperation As Boolean = False
End Class

Public Class ReadParameters
    Public Index As Integer = 0 'Used for multiple read operations
    Public Address As Long = 0
    Public Count As Long = 0
    Public Status As New MemoryDeviceInstance.StatusCallback 'Contains all the delegates (if connected)
    Public Timer As Stopwatch 'To monitor the transfer speed
    Public AbortOperation As Boolean = False
End Class

Public Class USER_SPI_Parameters
    Public Property USE_AUTO_DETECT As Boolean
    Public Property CMD_READ As Byte
    Public Property CMD_FAST_READ As Byte
    Public Property CMD_PROG As Byte
    Public Property CMD_SE As Byte
    Public Property CMD_WREN As Byte
    Public Property CMD_BE As Byte
    Public Property CMD_RDSR As Byte
    Public Property CMD_WRSR As Byte
    Public Property CMD_EWSR As Byte
    Public Property FLASH_SIZE As UInt32
    Public Property ADDRESSBITS As Integer
    Public Property ERASE_SIZE As UInt32
    Public Property ERASE_REQUIRED As Integer 'Casts to EraseRequirement
    Public Property PAGE_SIZE As Integer
    Public Property PAGE_SIZE_EXTENDED As Integer
    Public Property PROG_MODE As Integer 'Casts to FlashMemory.PageMode
    Public Property SEND_EWSR As Boolean
End Class

Public Enum SettingsMode
    FromRegistry
    FromIniFile
End Enum

Public Class FlashcatSettings
    Public Property LanguageName As String
    Public Property VOLT_SELECT As FCUSB_DEVICE.Voltage 'Selects output voltage and level
    Public Property OPERATION_MODE As DeviceMode = DeviceMode.SPI
    Public Property VERIFY_WRITE As Boolean 'Read back written data to compare write was successful
    Public Property RETRY_WRITE_ATTEMPTS As Integer 'Number of times to retry a write operation
    Public Property BIT_ENDIAN As Utilities.BitEndianMode = Utilities.BitEndianMode.BigEndian32 'Mirrors bits (not saved)
    Public Property BIT_SWAP As Utilities.BitSwapMode = Utilities.BitSwapMode.None 'Swaps nibbles/bytes/words (not saved)
    Public Property MULTI_CE As Integer '0 (do not use), else A=1<<CE_VALUE
    Public Property DISABLE_SE As Boolean = False 'This disables the erase sector command before each page write
    Public Property NOR_X8_MODE As Integer = 0 '0 = Disabled; 1=BYTE# and A-1; 2=Ignore DQ[8..15]
    'SPI Settings
    Public Property SPI_CLOCK_MAX As SPI.SPI_SPEED
    Public Property SQI_CLOCK_MAX As SPI.SQI_SPEED
    Public Property SPI_MODE As SPI.SPI_CLOCK_POLARITY 'MODE=0 
    Public Property SPI_EEPROM As String 'Name of the SERIAL EEPROM
    Public Property SPI_FASTREAD As Boolean
    Public Property SPI_USER As New USER_SPI_Parameters
    Public Property SPI_NAND_DISABLE_ECC As Boolean
    'I2C Settings
    Public Property I2C_MEM_ADDRESS As Byte 'Address by memory chips, usually A0
    Public Property I2C_DEV_ADDRESS As Byte 'Address used by peripherals
    Public Property I2C_SPEED As I2C_SPEED_MODE
    Public Property I2C_INDEX As Int32 'The device selected index
    'SWI Settings
    Public Property SWI_ADDRESS As Byte 'Slave Address
    'NAND Settings
    Public Property NAND_Preserve As Boolean = True 'We want to copy SPARE data before erase
    Public Property NAND_Verify As Boolean = False
    Public Property NAND_BadBlockMode As BadBlockMarker 'Indicates how BAD BLOCKS are detected
    Public Property NAND_SkipBadBlock As Boolean = True 'If a block fails to program, skip block and write data to the next block
    Public Property NAND_Layout As NandMemLayout = NandMemLayout.Separated
    Public Property NAND_Speed As NandMemSpeed = NandMemSpeed._20MHz
    Public Property NAND_UseRBx As Boolean = True
    Public Property NAND_CE_SELECT As Integer = 0

    'NAND ECC Settings
    Public Property ECC_FEATURE_ENABLED As Boolean
    'NOR Flash
    Public Property NOR_READ_ACCESS As Integer
    Public Property NOR_WE_PULSE As Integer
    'GENERAL
    Public Property S93_DEVICE As String 'Name of the part number
    Public Property S93_DEVICE_ORG As Integer '0=8-bit,1=16-bit
    Public Property SREC_DATAMODE As Integer  '0=8-bit,1=16-bit
    Public Property PARALLEL_EEPROM As String 'Name of the Parallel EEPROM
    Public Property PARALLEL_RAW_INDEX As Integer
    Public Property PARALLEL_RAW_TYPE As Integer '1=ROM;2=RAM
    'JTAG
    Public Property JTAG_SPEED As Integer 'JTAG.JTAG_SPEED
    'License
    Public Property LICENSE_KEY As String
    Public Property LICENSED_TO As String
    Public Property LICENSE_EXP As DateTime
    Public Property LICENSE_CRC As String
    Public Property PLUGIN_DEFAULT_DIR As String

    Private SettingsFile As SettingsIO

    Sub New(load_settings_from As SettingsMode)
        If load_settings_from = SettingsMode.FromRegistry Then
            SettingsFile = New SettingsIO_Registry()
        ElseIf load_settings_from = SettingsMode.FromIniFile Then
            SettingsFile = New SettingsIO_INI()
        End If
        Threading.Thread.CurrentThread.CurrentCulture = Globalization.CultureInfo.CreateSpecificCulture("en-US")
        Me.LanguageName = SettingsFile.GetValue("Language", "English")
        Me.LICENSE_KEY = SettingsFile.GetValue("LICENSE_KEY", "")
        Me.LICENSE_CRC = SettingsFile.GetValue("LICENSE_CRC", "")
        Dim date_str As String = SettingsFile.GetValue("LICENSE_DATE", "01/01/0001")
        Me.LICENSED_TO = SettingsFile.GetValue("LICENSE_NAME", "")
        If date_str.Equals("01/01/0001") OrElse date_str.Equals("1/1/0001") Then
            Me.LICENSE_EXP = New DateTime
        Else
            Me.LICENSE_EXP = DateTime.Parse(date_str)
        End If
        Me.MULTI_CE = SettingsFile.GetValue("MULTI_CE", 5)
        Me.VOLT_SELECT = CType(SettingsFile.GetValue("VOLTAGE", FCUSB_DEVICE.Voltage.V3_3), FCUSB_DEVICE.Voltage)
        Me.OPERATION_MODE = CType(SettingsFile.GetValue("OPERATION", 1), DeviceMode) 'Default is normal
        Me.VERIFY_WRITE = SettingsFile.GetValue("VERIFY", True)
        Me.RETRY_WRITE_ATTEMPTS = SettingsFile.GetValue("VERIFY_COUNT", 2)
        Me.BIT_ENDIAN = Utilities.BitEndianMode.BigEndian32
        Me.BIT_SWAP = Utilities.BitSwapMode.None
        Me.DISABLE_SE = SettingsFile.GetValue("DISABLE_SE", False)
        Me.NOR_X8_MODE = SettingsFile.GetValue("NOR_X8_MODE", 0)
        Me.SPI_CLOCK_MAX = CType(SettingsFile.GetValue("SPI_CLOCK_MAX", CInt(SPI.SPI_SPEED.MHZ_8)), SPI.SPI_SPEED)
        Me.SQI_CLOCK_MAX = CType(SettingsFile.GetValue("SPI_QUAD_SPEED", CInt(SPI.SQI_SPEED.MHZ_10)), SPI.SQI_SPEED)
        Me.SPI_FASTREAD = SettingsFile.GetValue("SPI_FASTREAD", False)
        Me.SPI_MODE = CType(SettingsFile.GetValue("SPI_MODE", SPI.SPI_CLOCK_POLARITY.SPI_MODE_0), SPI.SPI_CLOCK_POLARITY)
        Me.SPI_EEPROM = SettingsFile.GetValue("SPI_EEPROM", "")
        Me.SPI_NAND_DISABLE_ECC = SettingsFile.GetValue("SPI_NAND_ECC", False)
        Me.I2C_MEM_ADDRESS = CByte(SettingsFile.GetValue("I2C_ADDR", CInt(&HA0)))
        Me.I2C_DEV_ADDRESS = CByte(SettingsFile.GetValue("I2C_DEV_ADDR", CInt(&HAA)))
        Me.I2C_SPEED = CType(SettingsFile.GetValue("I2C_SPEED", I2C_SPEED_MODE._400kHz), I2C_SPEED_MODE)
        Me.I2C_INDEX = SettingsFile.GetValue("I2C_INDEX", -1)
        Me.SWI_ADDRESS = CByte(SettingsFile.GetValue("SWI_ADDR", CInt(&H0)))
        Me.NAND_Preserve = SettingsFile.GetValue("NAND_Preserve", True)
        Me.NAND_Verify = SettingsFile.GetValue("NAND_Verify", False)
        Me.NAND_BadBlockMode = CType(SettingsFile.GetValue("NAND_BadBlockFeature", BadBlockMarker.Disabled), BadBlockMarker)
        Me.NAND_SkipBadBlock = SettingsFile.GetValue("NAND_Mismatch", True)
        Me.NAND_Layout = CType(SettingsFile.GetValue("NAND_Layout", NandMemLayout.Separated), NandMemLayout)
        Me.NAND_Speed = CType(SettingsFile.GetValue("NAND_Speed", NandMemSpeed._20MHz), NandMemSpeed)
        Me.NAND_UseRBx = SettingsFile.GetValue("NAND_UseRBx", True)
        Me.NAND_CE_SELECT = SettingsFile.GetValue("NAND_CE_SELECT", 0)
        Me.ECC_FEATURE_ENABLED = SettingsFile.GetValue("ECC_ENABLED", False)
        Me.S93_DEVICE = SettingsFile.GetValue("S93_DEVICE_NAME", "")
        Me.S93_DEVICE_ORG = SettingsFile.GetValue("S93_ORG", 0)
        Me.SREC_DATAMODE = SettingsFile.GetValue("SREC_ORG", 0)
        Me.PARALLEL_EEPROM = SettingsFile.GetValue("PARALLEL_EEPROM", "")
        Me.PARALLEL_RAW_INDEX = SettingsFile.GetValue("PARALLEL_RAW_INDEX", 4)
        Me.PARALLEL_RAW_TYPE = SettingsFile.GetValue("PARALLEL_RAW_TYPE", 1)
        Me.JTAG_SPEED = SettingsFile.GetValue("JTAG_FREQ", 2) 'JTAG_SPEED._10MHZ
        Me.NOR_READ_ACCESS = SettingsFile.GetValue("NOR_READ_ACCESS", 200)
        Me.NOR_WE_PULSE = SettingsFile.GetValue("NOR_WE_PULSE", 125)
        Me.PLUGIN_DEFAULT_DIR = SettingsFile.GetValue("PLUGIN_DIR", "C:\")
        Me.SPI_USER.USE_AUTO_DETECT = SettingsFile.GetValue("SPI_USE_AUTO", True)
        Me.SPI_USER.CMD_READ = CByte(SettingsFile.GetValue("SPI_CMD_READ", &H3))
        Me.SPI_USER.CMD_FAST_READ = CByte(SettingsFile.GetValue("SPI_CMD_FAST_READ", &HB)) 'QUAD FAST READ is usually 0x0C
        Me.SPI_USER.CMD_PROG = CByte(SettingsFile.GetValue("SPI_CMD_PROG", &H2))
        Me.SPI_USER.CMD_SE = CByte(SettingsFile.GetValue("SPI_CMD_SE", &HD8))
        Me.SPI_USER.CMD_WREN = CByte(SettingsFile.GetValue("SPI_CMD_WREN", &H6))
        Me.SPI_USER.CMD_BE = CByte(SettingsFile.GetValue("SPI_CMD_BE", &HC7))
        Me.SPI_USER.CMD_RDSR = CByte(SettingsFile.GetValue("SPI_CMD_RDSR", &H5))
        Me.SPI_USER.CMD_WRSR = CByte(SettingsFile.GetValue("SPI_CMD_WRSR", &H1))
        Me.SPI_USER.CMD_EWSR = CByte(SettingsFile.GetValue("SPI_CMD_EWSR", &H50))
        Me.SPI_USER.FLASH_SIZE = SettingsFile.GetValue("SPI_FLASH_SIZE", 8388608UI)
        Me.SPI_USER.ADDRESSBITS = SettingsFile.GetValue("SPI_ADDRESSBITS", 24)
        Me.SPI_USER.ERASE_SIZE = SettingsFile.GetValue("SPI_ERASE_SIZE", &H10000UI)
        Me.SPI_USER.ERASE_REQUIRED = SettingsFile.GetValue("SPI_ERASE_REQUIRED", 1)
        Me.SPI_USER.PAGE_SIZE = SettingsFile.GetValue("SPI_PAGE_SIZE", 256)
        Me.SPI_USER.PAGE_SIZE_EXTENDED = SettingsFile.GetValue("SPI_PAGE_SIZE_EXTENDED", 0)
        Me.SPI_USER.PROG_MODE = SettingsFile.GetValue("SPI_PROG_MODE", 0) 'SPI_PROG.PageMode
        Me.SPI_USER.SEND_EWSR = SettingsFile.GetValue("SPI_SEND_EWSR", False)

        SettingsFile.ECC_Load()

    End Sub

    Public Sub Save()
        SettingsFile.SetValue("LICENSE_KEY", Me.LICENSE_KEY)
        SettingsFile.SetValue("LICENSE_NAME", Me.LICENSED_TO)
        SettingsFile.SetValue("LICENSE_DATE", Me.LICENSE_EXP.ToShortDateString)
        SettingsFile.SetValue("LICENSE_CRC", Me.LICENSE_CRC)
        SettingsFile.SetValue("MULTI_CE", Me.MULTI_CE)
        SettingsFile.SetValue("VOLTAGE", Me.VOLT_SELECT)
        SettingsFile.SetValue("OPERATION", Me.OPERATION_MODE)
        SettingsFile.SetValue("VERIFY", Me.VERIFY_WRITE)
        SettingsFile.SetValue("VERIFY_COUNT", Me.RETRY_WRITE_ATTEMPTS)
        SettingsFile.SetValue("ENDIAN", Me.BIT_ENDIAN)
        SettingsFile.SetValue("BITSWAP", Me.BIT_SWAP)
        SettingsFile.SetValue("DISABLE_SE", Me.DISABLE_SE)
        SettingsFile.SetValue("NOR_X8_MODE", Me.NOR_X8_MODE)
        SettingsFile.SetValue("SPI_CLOCK_MAX", CInt(Me.SPI_CLOCK_MAX))
        SettingsFile.SetValue("SPI_MODE", Me.SPI_MODE)
        SettingsFile.SetValue("SPI_EEPROM", Me.SPI_EEPROM)
        SettingsFile.SetValue("SPI_FASTREAD", Me.SPI_FASTREAD)
        SettingsFile.SetValue("SPI_NAND_ECC", Me.SPI_NAND_DISABLE_ECC)
        SettingsFile.SetValue("SPI_QUAD_SPEED", CInt(Me.SQI_CLOCK_MAX))
        SettingsFile.SetValue("I2C_ADDR", CInt(I2C_MEM_ADDRESS))
        SettingsFile.SetValue("I2C_DEV_ADDR", CInt(I2C_DEV_ADDRESS))
        SettingsFile.SetValue("I2C_SPEED", CInt(I2C_SPEED))
        SettingsFile.SetValue("I2C_INDEX", CInt(I2C_INDEX))
        SettingsFile.SetValue("SWI_ADDR", CInt(SWI_ADDRESS))
        SettingsFile.SetValue("NAND_Preserve", Me.NAND_Preserve)
        SettingsFile.SetValue("NAND_Verify", Me.NAND_Verify)
        SettingsFile.SetValue("NAND_BadBlockFeature", Me.NAND_BadBlockMode)
        SettingsFile.SetValue("NAND_Mismatch", Me.NAND_SkipBadBlock)
        SettingsFile.SetValue("NAND_Layout", Me.NAND_Layout)
        SettingsFile.SetValue("NAND_Speed", Me.NAND_Speed)
        SettingsFile.SetValue("NAND_UseRBx", Me.NAND_UseRBx)
        SettingsFile.SetValue("NAND_CE_SELECT", Me.NAND_CE_SELECT)
        SettingsFile.SetValue("Language", LanguageName)
        SettingsFile.SetValue("ECC_ENABLED", Me.ECC_FEATURE_ENABLED)
        SettingsFile.SetValue("S93_DEVICE_NAME", Me.S93_DEVICE)
        SettingsFile.SetValue("S93_ORG", Me.S93_DEVICE_ORG)
        SettingsFile.SetValue("SREC_ORG", Me.SREC_DATAMODE)
        SettingsFile.SetValue("PARALLEL_EEPROM", Me.PARALLEL_EEPROM)
        SettingsFile.SetValue("PARALLEL_RAW_INDEX", Me.PARALLEL_RAW_INDEX)
        SettingsFile.SetValue("PARALLEL_RAW_TYPE", Me.PARALLEL_RAW_TYPE)
        SettingsFile.SetValue("JTAG_FREQ", Me.JTAG_SPEED)
        SettingsFile.SetValue("NOR_READ_ACCESS", Me.NOR_READ_ACCESS)
        SettingsFile.SetValue("NOR_WE_PULSE", Me.NOR_WE_PULSE)
        SettingsFile.SetValue("PLUGIN_DIR", Me.PLUGIN_DEFAULT_DIR)
        SettingsFile.SetValue("SPI_USE_AUTO", Me.SPI_USER.USE_AUTO_DETECT)
        SettingsFile.SetValue("SPI_CMD_READ", Me.SPI_USER.CMD_READ)
        SettingsFile.SetValue("SPI_CMD_FAST_READ", Me.SPI_USER.CMD_FAST_READ)
        SettingsFile.SetValue("SPI_CMD_PROG", Me.SPI_USER.CMD_PROG)
        SettingsFile.SetValue("SPI_CMD_SE", Me.SPI_USER.CMD_SE)
        SettingsFile.SetValue("SPI_CMD_WREN", Me.SPI_USER.CMD_WREN)
        SettingsFile.SetValue("SPI_CMD_BE", Me.SPI_USER.CMD_BE)
        SettingsFile.SetValue("SPI_CMD_RDSR", Me.SPI_USER.CMD_RDSR)
        SettingsFile.SetValue("SPI_CMD_WRSR", Me.SPI_USER.CMD_WRSR)
        SettingsFile.SetValue("SPI_CMD_EWSR", Me.SPI_USER.CMD_EWSR)
        SettingsFile.SetValue("SPI_FLASH_SIZE", Me.SPI_USER.FLASH_SIZE)
        SettingsFile.SetValue("SPI_ADDRESSBITS", Me.SPI_USER.ADDRESSBITS)
        SettingsFile.SetValue("SPI_ERASE_SIZE", Me.SPI_USER.ERASE_SIZE)
        SettingsFile.SetValue("SPI_ERASE_REQUIRED", Me.SPI_USER.ERASE_REQUIRED)
        SettingsFile.SetValue("SPI_PAGE_SIZE", Me.SPI_USER.PAGE_SIZE)
        SettingsFile.SetValue("SPI_PAGE_SIZE_EXTENDED", Me.SPI_USER.PAGE_SIZE_EXTENDED)
        SettingsFile.SetValue("SPI_PROG_MODE", Me.SPI_USER.PROG_MODE)
        SettingsFile.SetValue("SPI_SEND_EWSR", Me.SPI_USER.SEND_EWSR)

        SettingsFile.ECC_Save()

        SettingsFile.Save()
    End Sub

    Public Shared Function NandMemSpeedToString(speed As NandMemSpeed) As String
        Select Case speed
            Case NandMemSpeed._20MHz
                Return "20MHz"
            Case NandMemSpeed._10MHz
                Return "10MHz"
            Case NandMemSpeed._5MHz
                Return "5MHz"
            Case NandMemSpeed._1MHz
                Return "1MHz"
            Case Else
                Return "ERROR"
        End Select
    End Function

    Public Shared Function DeviceModetoString(mode As DeviceMode) As String
        Select Case mode
            Case DeviceMode.SPI
                Return "SPI"
            Case DeviceMode.JTAG
                Return "JTAG"
            Case DeviceMode.I2C_EEPROM
                Return "I2C EEPROM"
            Case DeviceMode.SPI_EEPROM
                Return "SPI EEPROM"
            Case DeviceMode.PNOR
                Return "Parallel NOR"
            Case DeviceMode.PNAND
                Return "Parallel NAND"
            Case DeviceMode.ONE_WIRE
                Return "One-Wire"
            Case DeviceMode.SPI_NAND
                Return "SPI NAND"
            Case DeviceMode.EPROM
                Return "EPROM"
            Case DeviceMode.HyperFlash
                Return "HyperFlash"
            Case DeviceMode.Microwire
                Return "Microwire"
            Case DeviceMode.SQI
                Return "QUAD SPI"
            Case DeviceMode.EMMC
                Return "EMMC"
            Case DeviceMode.FWH
                Return "FWH"
            Case DeviceMode.DFU
                Return "DFU"
            Case DeviceMode.P_EEPROM
                Return "Parallel EEPROM"
            Case DeviceMode.Unspecified
                Return "Unspecified"
            Case Else
                Return "Unknown"
        End Select
    End Function

    Public Sub SetPrefferedScript(name As String, id As UInt32)
        SettingsFile.SetValue("SCRIPT_" & id.ToString, name)
    End Sub

    Public Function GetPrefferedScript(id As UInt32) As String
        Return SettingsFile.GetValue("SCRIPT_" & id.ToString, "")
    End Function

End Class

Public Interface SettingsIO
    Function Save() As Boolean
    Sub ECC_Load()
    Function ECC_Save() As Boolean
    Function GetValue(Name As String, DefaultValue As String) As String
    Function GetValue(Name As String, DefaultValue As Boolean) As Boolean
    Function GetValue(Name As String, DefaultValue As Integer) As Integer
    Function GetValue(Name As String, DefaultValue As UInteger) As UInteger
    Function GetData(Name As String) As Byte()
    Function SetValue(Name As String, Value As String) As Boolean
    Function SetValue(Name As String, Value As Boolean) As Boolean
    Function SetValue(Name As String, Value As Integer) As Boolean
    Function SetValue(Name As String, Value As UInteger) As Boolean
    Function SetData(Name As String, data() As Byte) As Boolean
End Interface

Public Class SettingsIO_INI : Implements SettingsIO
    Private ini_dictionary As New Dictionary(Of String, String)
    Private app_ini_file As New IO.FileInfo("app_settings.ini")
    Private ecc_ini_file As New IO.FileInfo("ecc_settings.ini")

    Sub New()
        If app_ini_file.Exists Then
            Using ini_reader As IO.StreamReader = app_ini_file.OpenText
                While Not ini_reader.Peek = -1
                    Dim cfg_line As String = ini_reader.ReadLine().Trim()
                    If Not (cfg_line = "" OrElse cfg_line.StartsWith("#")) Then
                        Dim tab_ind As Integer = cfg_line.IndexOf(ChrW(9)) 'Split by tab char
                        If tab_ind > 0 Then
                            Dim key_name As String = cfg_line.Substring(0, tab_ind)
                            Dim key_value As String = cfg_line.Substring(tab_ind + 1)
                            ini_dictionary.Add(key_name, key_value)
                        End If
                    End If
                End While
            End Using
        End If
    End Sub

    Public Sub ECC_Load() Implements SettingsIO.ECC_Load
        If ecc_ini_file.Exists Then
            Dim ecc_settings As New List(Of ECC_Configuration_Entry)
            Dim ecc_entry As ECC_Configuration_Entry = Nothing
            Using ini_reader As IO.StreamReader = ecc_ini_file.OpenText
                While Not ini_reader.Peek = -1
                    Dim cfg_line As String = ini_reader.ReadLine().Trim()
                    If Not (cfg_line = "" OrElse cfg_line.StartsWith("#")) Then
                        If cfg_line.ToUpper.Equals("START_CONFIGURATION") Then
                            ecc_entry = New ECC_Configuration_Entry
                        ElseIf cfg_line.ToUpper.Equals("END_CONFIGURATION") Then
                            ecc_settings.Add(ecc_entry)
                        Else
                            Dim tab_ind As Integer = cfg_line.IndexOf(ChrW(9)) 'Split by tab char
                            If tab_ind > 0 Then
                                Dim key_name As String = cfg_line.Substring(0, tab_ind)
                                Dim key_value As String = cfg_line.Substring(tab_ind + 1)
                                If key_name.ToUpper.Equals("Algorithm".ToUpper()) Then
                                    If IsNumeric(key_value) Then
                                        ecc_entry.Algorithm = CType(CInt(key_value), ecc_algorithum)
                                    Else
                                        If key_value.ToUpper.Equals("HAMMING") Then
                                            ecc_entry.Algorithm = ecc_algorithum.hamming
                                        ElseIf key_value.ToUpper.Equals("REEDSOLOMON") Then
                                            ecc_entry.Algorithm = ecc_algorithum.reedsolomon
                                        ElseIf key_value.ToUpper.Equals("BCH") Then
                                            ecc_entry.Algorithm = ecc_algorithum.bch
                                        End If
                                    End If
                                ElseIf key_name.ToUpper.Equals("Selected".ToUpper()) Then
                                    ecc_entry.Selected = CBool(key_value)
                                ElseIf key_name.ToUpper.Equals("ChunkSize".ToUpper()) Then
                                    ecc_entry.ChunkSize = CUShort(key_value)
                                ElseIf key_name.ToUpper.Equals("InitialOffset".ToUpper()) Then
                                    ecc_entry.InitialOffset = CUShort(key_value)
                                ElseIf key_name.ToUpper.Equals("Spacing".ToUpper()) Then
                                    ecc_entry.Spacing = CUShort(key_value)
                                ElseIf key_name.ToUpper.Equals("BitError".ToUpper()) Then
                                    ecc_entry.BitError = CByte(key_value)
                                ElseIf key_name.ToUpper.Equals("SymbolSize".ToUpper()) Then
                                    ecc_entry.RsSymSize = CByte(key_value)
                                ElseIf key_name.ToUpper.Equals("ReverseData".ToUpper()) Then
                                    ecc_entry.ECC_Reverse = CBool(key_value)
                                End If
                            End If
                        End If
                    End If
                End While
                NAND_ECC_CFG = ecc_settings.ToArray()
            End Using
        End If
    End Sub

    Public Function ECC_Save() As Boolean Implements SettingsIO.ECC_Save
        Try
            If ecc_ini_file.Exists Then ecc_ini_file.Delete()
            If NAND_ECC_CFG IsNot Nothing AndAlso NAND_ECC_CFG.Length > 0 Then
                Using ini_writer As IO.StreamWriter = ecc_ini_file.CreateText()
                    ini_writer.WriteLine("#ECC settings file for FlashcatUSB")
                    For i = 0 To NAND_ECC_CFG.Length - 1
                        ini_writer.WriteLine("START_CONFIGURATION")
                        ini_writer.WriteLine("Algorithm" & ChrW(9) & NAND_ECC_CFG(i).Algorithm.ToString)
                        ini_writer.WriteLine("Selected" & ChrW(9) & NAND_ECC_CFG(i).Selected.ToString)
                        ini_writer.WriteLine("ChunkSize" & ChrW(9) & NAND_ECC_CFG(i).ChunkSize.ToString)
                        ini_writer.WriteLine("InitialOffset" & ChrW(9) & NAND_ECC_CFG(i).InitialOffset.ToString)
                        ini_writer.WriteLine("Spacing" & ChrW(9) & NAND_ECC_CFG(i).Spacing.ToString)
                        ini_writer.WriteLine("BitError" & ChrW(9) & NAND_ECC_CFG(i).BitError.ToString)
                        ini_writer.WriteLine("SymbolSize" & ChrW(9) & NAND_ECC_CFG(i).RsSymSize.ToString)
                        ini_writer.WriteLine("ReverseData" & ChrW(9) & NAND_ECC_CFG(i).ECC_Reverse.ToString)
                        ini_writer.WriteLine("END_CONFIGURATION")
                    Next
                End Using
            End If
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As String) As String Implements SettingsIO.GetValue
        Try
            If Not ini_dictionary.ContainsKey(Name) Then Return DefaultValue
            Return ini_dictionary(Name)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As Boolean) As Boolean Implements SettingsIO.GetValue
        Try
            If Not ini_dictionary.ContainsKey(Name) Then Return DefaultValue
            Return Boolean.Parse(ini_dictionary(Name))
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As Integer) As Integer Implements SettingsIO.GetValue
        Try
            If Not ini_dictionary.ContainsKey(Name) Then Return DefaultValue
            Return Int32.Parse(ini_dictionary(Name))
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As UInteger) As UInteger Implements SettingsIO.GetValue
        Try
            If Not ini_dictionary.ContainsKey(Name) Then Return DefaultValue
            Return UInt32.Parse(ini_dictionary(Name))
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetData(Name As String) As Byte() Implements SettingsIO.GetData
        If Not ini_dictionary.ContainsKey(Name) Then Return Nothing
        Dim hex_str As String = ini_dictionary(Name)
        Return Utilities.Bytes.FromHexString(hex_str)
    End Function

    Public Function SetValue(Name As String, Value As String) As Boolean Implements SettingsIO.SetValue
        ini_dictionary(Name) = Value
        Return True
    End Function

    Public Function SetValue(Name As String, Value As Boolean) As Boolean Implements SettingsIO.SetValue
        ini_dictionary(Name) = Value.ToString()
        Return True
    End Function

    Public Function SetValue(Name As String, Value As Integer) As Boolean Implements SettingsIO.SetValue
        ini_dictionary(Name) = Value.ToString()
        Return True
    End Function

    Public Function SetValue(Name As String, Value As UInteger) As Boolean Implements SettingsIO.SetValue
        ini_dictionary(Name) = Value.ToString()
        Return True
    End Function

    Public Function SetData(Name As String, data() As Byte) As Boolean Implements SettingsIO.SetData
        Dim hex_str As String = Utilities.Bytes.ToHexString(data)
        ini_dictionary(Name) = hex_str
        Return True
    End Function

    Private Function SettingsIO_Save() As Boolean Implements SettingsIO.Save
        Try
            app_ini_file.Delete()
            Using ini_writer As IO.StreamWriter = app_ini_file.CreateText()
                ini_writer.WriteLine("#Application settings file for FlashcatUSB")
                ini_writer.WriteLine("#Format: SETTING_NAME<TAB>SETTING_VALUE")
                For Each name In ini_dictionary.Keys
                    ini_writer.WriteLine(name & ChrW(9) & ini_dictionary(name))
                Next
            End Using
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function
End Class

#If NET9_0 Then
Public Class SettingsIO_Registry : Implements SettingsIO

    Public Sub ECC_Load() Implements SettingsIO.ECC_Load
        Throw New NotImplementedException()
    End Sub

    Public Function ECC_Save() As Boolean Implements SettingsIO.ECC_Save
        Throw New NotImplementedException()
    End Function

    Public Function GetValue(Name As String, DefaultValue As String) As String Implements SettingsIO.GetValue
        Throw New NotImplementedException()
    End Function

    Public Function GetValue(Name As String, DefaultValue As Boolean) As Boolean Implements SettingsIO.GetValue
        Throw New NotImplementedException()
    End Function

    Public Function GetValue(Name As String, DefaultValue As Integer) As Integer Implements SettingsIO.GetValue
        Throw New NotImplementedException()
    End Function

    Public Function GetValue(Name As String, DefaultValue As UInteger) As UInteger Implements SettingsIO.GetValue
        Throw New NotImplementedException()
    End Function

    Public Function GetData(Name As String) As Byte() Implements SettingsIO.GetData
        Throw New NotImplementedException()
    End Function

    Public Function SetValue(Name As String, Value As String) As Boolean Implements SettingsIO.SetValue
        Throw New NotImplementedException()
    End Function

    Public Function SetValue(Name As String, Value As Boolean) As Boolean Implements SettingsIO.SetValue
        Throw New NotImplementedException()
    End Function

    Public Function SetValue(Name As String, Value As Integer) As Boolean Implements SettingsIO.SetValue
        Throw New NotImplementedException()
    End Function

    Public Function SetValue(Name As String, Value As UInteger) As Boolean Implements SettingsIO.SetValue
        Throw New NotImplementedException()
    End Function

    Public Function SetData(Name As String, data() As Byte) As Boolean Implements SettingsIO.SetData
        Throw New NotImplementedException()
    End Function

    Public Function Save() As Boolean Implements SettingsIO.Save
        Throw New NotImplementedException()
    End Function
End Class
#Else

Public Class SettingsIO_Registry : Implements SettingsIO
    Private Const REGKEY As String = "Software\EmbComputers\FlashcatUSB\"

    Sub New()
        Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree)
        If key Is Nothing Then Microsoft.Win32.Registry.CurrentUser.CreateSubKey(REGKEY)
    End Sub

    Public Sub ECC_Load() Implements SettingsIO.ECC_Load
        Dim root_key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree)
        If root_key.GetSubKeyNames().Contains("ECC") Then
            Dim ecc_key As Microsoft.Win32.RegistryKey = root_key.OpenSubKey("ECC")
            Dim CFGS() As String = ecc_key.GetSubKeyNames()
            If CFGS IsNot Nothing AndAlso CFGS.Length > 0 Then
                ReDim NAND_ECC_CFG(CFGS.Length - 1)
                For i = 0 To NAND_ECC_CFG.Length - 1
                    Dim sub_key As Microsoft.Win32.RegistryKey = ecc_key.OpenSubKey(CFGS(i))
                    NAND_ECC_CFG(i) = New ECC_Configuration_Entry
                    NAND_ECC_CFG(i).Algorithm = CType(CInt(sub_key.GetValue("Algorithm")), ecc_algorithum)
                    NAND_ECC_CFG(i).Selected = CBool(sub_key.GetValue("Selected"))
                    NAND_ECC_CFG(i).ChunkSize = CUShort(sub_key.GetValue("ChunkSize"))
                    NAND_ECC_CFG(i).InitialOffset = CUShort(sub_key.GetValue("InitialOffset"))
                    NAND_ECC_CFG(i).Spacing = CUShort(sub_key.GetValue("Spacing"))
                    NAND_ECC_CFG(i).BitError = CByte(sub_key.GetValue("BitError"))
                    NAND_ECC_CFG(i).RsSymSize = CByte(sub_key.GetValue("SymSize"))
                    NAND_ECC_CFG(i).ECC_Reverse = CBool(sub_key.GetValue("ReverseData"))
                    If NAND_ECC_CFG(i).ChunkSize = 0 Then NAND_ECC_CFG(i).ChunkSize = 512
                Next
            End If
        End If
    End Sub

    Public Function ECC_Save() As Boolean Implements SettingsIO.ECC_Save
        Try
            Dim root_key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree)
            If root_key.GetSubKeyNames().Contains("ECC") Then
                root_key.DeleteSubKeyTree("ECC")
            End If
            If NAND_ECC_CFG Is Nothing Then Return False
            Dim ecc_key As Microsoft.Win32.RegistryKey = root_key.CreateSubKey("ECC")
            For i = 1 To NAND_ECC_CFG.Length
                Dim sub_key As Microsoft.Win32.RegistryKey = ecc_key.CreateSubKey("Profile_" & i.ToString)
                sub_key.SetValue("Selected", NAND_ECC_CFG(i - 1).Selected.ToString)
                sub_key.SetValue("ChunkSize", CUShort(NAND_ECC_CFG(i - 1).ChunkSize))
                sub_key.SetValue("InitialOffset", CUShort(NAND_ECC_CFG(i - 1).InitialOffset))
                sub_key.SetValue("Spacing", CUShort(NAND_ECC_CFG(i - 1).Spacing))
                sub_key.SetValue("Algorithm", CInt(NAND_ECC_CFG(i - 1).Algorithm))
                sub_key.SetValue("BitError", CInt(NAND_ECC_CFG(i - 1).BitError))
                sub_key.SetValue("SymSize", CInt(NAND_ECC_CFG(i - 1).RsSymSize))
                sub_key.SetValue("ReverseData", NAND_ECC_CFG(i - 1).ECC_Reverse.ToString)
            Next
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As String) As String Implements SettingsIO.GetValue
        Try
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY)
            If key Is Nothing Then Return DefaultValue
            Dim o As Object = key.GetValue(Name)
            If o Is Nothing Then Return DefaultValue
            Return CStr(o)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As Boolean) As Boolean Implements SettingsIO.GetValue
        Try
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY)
            If key Is Nothing Then Return DefaultValue
            Dim o As Object = key.GetValue(Name)
            If o Is Nothing Then Return DefaultValue
            Return CBool(o)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As Integer) As Integer Implements SettingsIO.GetValue
        Try
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY)
            If key Is Nothing Then Return DefaultValue
            Dim o As Object = key.GetValue(Name)
            If o Is Nothing Then Return DefaultValue
            Return CInt(o)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetValue(Name As String, DefaultValue As UInteger) As UInteger Implements SettingsIO.GetValue
        Try
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY)
            If key Is Nothing Then Return DefaultValue
            Dim o As Object = key.GetValue(Name)
            If o Is Nothing Then Return DefaultValue
            Return CUInt(o)
        Catch ex As Exception
            Return DefaultValue
        End Try
    End Function

    Public Function GetData(Name As String) As Byte() Implements SettingsIO.GetData
        Try
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY)
            If key Is Nothing Then Return Nothing
            Dim o As Object = key.GetValue(Name)
            If o Is Nothing Then Return Nothing
            Return CType(o, Byte())
        Catch ex As Exception
            Return Nothing
        End Try
    End Function

    Public Function SetValue(Name As String, Value As String) As Boolean Implements SettingsIO.SetValue
        Try
            Dim permission = Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, permission)
            key.SetValue(Name, Value)
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function SetValue(Name As String, Value As Boolean) As Boolean Implements SettingsIO.SetValue
        Try
            Dim permission = Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, permission)
            If key Is Nothing Then
                Microsoft.Win32.Registry.CurrentUser.CreateSubKey(REGKEY)
                key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, True)
            End If
            key.SetValue(Name, Value)
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function SetValue(Name As String, Value As Integer) As Boolean Implements SettingsIO.SetValue
        Try
            Dim permission = Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, permission)
            key.SetValue(Name, Value)
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function SetValue(Name As String, Value As UInteger) As Boolean Implements SettingsIO.SetValue
        Try
            Dim permission = Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, permission)
            key.SetValue(Name, Value)
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function SetData(Name As String, data() As Byte) As Boolean Implements SettingsIO.SetData
        Try
            Dim permission = Microsoft.Win32.RegistryKeyPermissionCheck.ReadWriteSubTree
            Dim key As Microsoft.Win32.RegistryKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(REGKEY, permission)
            key.SetValue(Name, data)
            Return True
        Catch ex As Exception
            Return False
        End Try

    End Function

    Public Function Save() As Boolean Implements SettingsIO.Save
        Return True 'Reg saves automatically
    End Function



End Class
#End If


