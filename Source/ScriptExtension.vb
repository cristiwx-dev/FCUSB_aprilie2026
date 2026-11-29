Imports System.Threading
Imports FlashcatUSB.EC_ScriptEngine
Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.FlashcatFwLogic
Imports FlashcatUSB.JTAG
Imports FlashcatUSB.MemoryInterface
Imports FlashcatUSB.USB

Public Class ScriptExtension
    Private Delegate Function ScriptFunction(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
    Private MyProcessor As EC_ScriptEngine.Processor
    Private FCUSB_IF As FlashcatInterface = Nothing

    Public Property FCUSB_SelectedIndex As Integer = 0 'If multiple FCUSB connected, set this to select which one the script engine will use

    Public Event Connected_Event(m_usb As MemoryDeviceUSB, blk_size As Int32, ByRef mem_inst As MemoryDeviceInstance)

    Sub New(processor As EC_ScriptEngine.Processor, fc_if As FlashcatInterface)
        Me.MyProcessor = processor
        Me.FCUSB_IF = fc_if
        AddInternalMethods()
    End Sub

    Private Sub AddInternalMethods()
        Dim MEM_CMD As New ScriptCmd("MEMORY")
        MEM_CMD.Add("name", Nothing, New ScriptFunction(AddressOf c_mem_name))
        MEM_CMD.Add("size", Nothing, New ScriptFunction(AddressOf c_mem_size))
        MEM_CMD.Add("write", {CmdPrm.Data, CmdPrm.UInteger, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_mem_write))
        MEM_CMD.Add("read", {CmdPrm.UInteger, CmdPrm.Integer, CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_mem_read))
        MEM_CMD.Add("wait", Nothing, New ScriptFunction(AddressOf c_mem_wait))
        MEM_CMD.Add("readstring", {CmdPrm.UInteger}, New ScriptFunction(AddressOf c_mem_readstring))
        MEM_CMD.Add("readverify", {CmdPrm.UInteger, CmdPrm.Integer}, New ScriptFunction(AddressOf c_mem_readverify))
        MEM_CMD.Add("redundant", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_mem_readredundant))
        MEM_CMD.Add("sectorcount", Nothing, New ScriptFunction(AddressOf c_mem_sectorcount))
        MEM_CMD.Add("sectorsize", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_mem_sectorsize))
        MEM_CMD.Add("erasesector", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_mem_erasesector))
        MEM_CMD.Add("erasebulk", Nothing, New ScriptFunction(AddressOf c_mem_erasebulk))
        MEM_CMD.Add("exist", Nothing, New ScriptFunction(AddressOf c_mem_exist))
        Me.MyProcessor.AddScriptNest(MEM_CMD)
        Dim NAND_CMD As New ScriptCmd("NAND")
        NAND_CMD.Add("writepage", {CmdPrm.Data, CmdPrm.Integer, CmdPrm.Integer_Optional, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_nand_writepage))
        NAND_CMD.Add("getfeature", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_nand_getfeature))
        NAND_CMD.Add("setfeature", {CmdPrm.Integer, CmdPrm.Integer}, New ScriptFunction(AddressOf c_nand_setfeature))
        NAND_CMD.Add("otp_read", Nothing, New ScriptFunction(AddressOf c_nand_otp_read))
        Me.MyProcessor.AddScriptNest(NAND_CMD)
        Dim SPI_CMD As New ScriptCmd("SPI")
        SPI_CMD.Add("writeenable", Nothing, New ScriptFunction(AddressOf c_spi_writeenable)) 'Undocumented
        SPI_CMD.Add("clock", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_spi_clock))
        SPI_CMD.Add("mode", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_spi_mode))
        SPI_CMD.Add("database", {CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_spi_database))
        SPI_CMD.Add("getsr", {CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_spi_getsr))
        SPI_CMD.Add("setsr", {CmdPrm.Data}, New ScriptFunction(AddressOf c_spi_setsr))
        SPI_CMD.Add("writeread", {CmdPrm.Data, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_spi_writeread))
        SPI_CMD.Add("raw", {CmdPrm.Data, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_spi_raw)) 'Undocumented
        SPI_CMD.Add("prog", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_spi_prog)) 'Undocumented
        Me.MyProcessor.AddScriptNest(SPI_CMD)
        Dim MW_CMD As New ScriptCmd("MW")
        MW_CMD.Add("prog", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_mw_prog)) 'Undocumented
        Me.MyProcessor.AddScriptNest(MW_CMD)
        Dim JTAG_CMD As New ScriptCmd("JTAG")
        JTAG_CMD.Add("idcode", Nothing, New ScriptFunction(AddressOf c_jtag_idcode))
        JTAG_CMD.Add("config", {CmdPrm.String_Optional}, New ScriptFunction(AddressOf c_jtag_config))
        JTAG_CMD.Add("select", {CmdPrm.Integer}, New ScriptFunction(AddressOf c_jtag_select))
        JTAG_CMD.Add("print", Nothing, New ScriptFunction(AddressOf c_jtag_print))
        JTAG_CMD.Add("clear", Nothing, New ScriptFunction(AddressOf c_jtag_clear))
        JTAG_CMD.Add("set", {CmdPrm.Integer, CmdPrm.String}, New ScriptFunction(AddressOf c_jtag_set))
        JTAG_CMD.Add("add", {CmdPrm.String}, New ScriptFunction(AddressOf c_jtag_add))
        JTAG_CMD.Add("validate", Nothing, New ScriptFunction(AddressOf c_jtag_validate))
        JTAG_CMD.Add("writeword", {CmdPrm.UInteger, CmdPrm.UInteger}, New ScriptFunction(AddressOf c_jtag_write32))
        JTAG_CMD.Add("readword", {CmdPrm.UInteger}, New ScriptFunction(AddressOf c_jtag_read32))
        JTAG_CMD.Add("control", {CmdPrm.UInteger}, New ScriptFunction(AddressOf c_jtag_control))
        JTAG_CMD.Add("memoryinit", {CmdPrm.String, CmdPrm.UInteger_Optional, CmdPrm.UInteger_Optional}, New ScriptFunction(AddressOf c_jtag_memoryinit))
        JTAG_CMD.Add("debug", {CmdPrm.Bool}, New ScriptFunction(AddressOf c_jtag_debug))
        JTAG_CMD.Add("cpureset", Nothing, New ScriptFunction(AddressOf c_jtag_cpureset))
        JTAG_CMD.Add("runsvf", {CmdPrm.Data}, New ScriptFunction(AddressOf c_jtag_runsvf))
        JTAG_CMD.Add("runxsvf", {CmdPrm.Data}, New ScriptFunction(AddressOf c_jtag_runxsvf))
        JTAG_CMD.Add("shiftdr", {CmdPrm.Data, CmdPrm.Integer, CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_jtag_shiftdr))
        JTAG_CMD.Add("shiftir", {CmdPrm.Data, CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_jtag_shiftir))
        JTAG_CMD.Add("shiftout", {CmdPrm.Data, CmdPrm.Integer, CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_jtag_shiftout))
        JTAG_CMD.Add("tapreset", Nothing, New ScriptFunction(AddressOf c_jtag_tapreset))
        JTAG_CMD.Add("state", {CmdPrm.String}, New ScriptFunction(AddressOf c_jtag_state))
        JTAG_CMD.Add("graycode", {CmdPrm.Integer, CmdPrm.Bool_Optional}, New ScriptFunction(AddressOf c_jtag_graycode))
        JTAG_CMD.Add("setdelay", {CmdPrm.Integer, CmdPrm.Integer}, New ScriptFunction(AddressOf c_jtag_setdelay)) 'Legacy support
        JTAG_CMD.Add("exitstate", {CmdPrm.Bool}, New ScriptFunction(AddressOf c_jtag_exitstate)) 'SVF player option
        JTAG_CMD.Add("epc2_read", Nothing, New ScriptFunction(AddressOf c_jtag_epc2_read))
        JTAG_CMD.Add("epc2_write", {CmdPrm.Data, CmdPrm.Data}, New ScriptFunction(AddressOf c_jtag_epc2_write))
        JTAG_CMD.Add("epc2_erase", Nothing, New ScriptFunction(AddressOf c_jtag_epc2_erase))
        Me.MyProcessor.AddScriptNest(JTAG_CMD)
        Dim BSDL_CMD As New ScriptCmd("BSDL")
        BSDL_CMD.Add("new", {CmdPrm.String, CmdPrm.String, CmdPrm.String_Optional}, New ScriptFunction(AddressOf c_bsdl_new))
        BSDL_CMD.Add("find", {CmdPrm.String, CmdPrm.String_Optional}, New ScriptFunction(AddressOf c_bsdl_find))
        BSDL_CMD.Add("parameter", {CmdPrm.String, CmdPrm.UInteger}, New ScriptFunction(AddressOf c_bsdl_param))
        Me.MyProcessor.AddScriptNest(BSDL_CMD)
        Dim JTAG_BSP As New ScriptCmd("BoundaryScan")
        JTAG_BSP.Add("setup", Nothing, New ScriptFunction(AddressOf c_bsp_setup))
        JTAG_BSP.Add("init", {CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_bsp_init))
        JTAG_BSP.Add("addpin", {CmdPrm.String, CmdPrm.Integer, CmdPrm.Integer, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_bsp_addpin))
        JTAG_BSP.Add("setbsr", {CmdPrm.Integer, CmdPrm.Integer, CmdPrm.Bool}, New ScriptFunction(AddressOf c_bsp_setbsr))
        JTAG_BSP.Add("writebsr", Nothing, New ScriptFunction(AddressOf c_bsp_writebsr))
        JTAG_BSP.Add("detect", Nothing, New ScriptFunction(AddressOf c_bsp_detect))
        Me.MyProcessor.AddScriptNest(JTAG_BSP)
        Dim PAR_CMD As New ScriptCmd("parallel")
        PAR_CMD.Add("test", Nothing, New ScriptFunction(AddressOf c_parallel_test))
        PAR_CMD.Add("command", {CmdPrm.UInteger, CmdPrm.UInteger}, New ScriptFunction(AddressOf c_parallel_command))
        PAR_CMD.Add("write", {CmdPrm.UInteger, CmdPrm.UInteger}, New ScriptFunction(AddressOf c_parallel_write))
        PAR_CMD.Add("read", {CmdPrm.UInteger}, New ScriptFunction(AddressOf c_parallel_read))
        PAR_CMD.Add("io", {CmdPrm.String, CmdPrm.String, CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_parallel_io))
        Me.MyProcessor.AddScriptNest(PAR_CMD)
        Dim LOADOPT As New ScriptCmd("load") 'Undocumented
        LOADOPT.Add("firmware", Nothing, New ScriptFunction(AddressOf c_load_firmware))
        LOADOPT.Add("logic", Nothing, New ScriptFunction(AddressOf c_load_logic))
        LOADOPT.Add("erase", Nothing, New ScriptFunction(AddressOf c_load_erase))
        LOADOPT.Add("bootloader", {CmdPrm.Data}, New ScriptFunction(AddressOf c_load_bootloader))
        LOADOPT.Add("eeprom", {CmdPrm.Data}, New ScriptFunction(AddressOf c_load_eeprom))
        LOADOPT.Add("unique", Nothing, New ScriptFunction(AddressOf c_load_unique))
        Me.MyProcessor.AddScriptNest(LOADOPT)
        Dim READOPT As New ScriptCmd("read") 'Undocumented
        READOPT.Add("eeprom", {CmdPrm.Integer_Optional}, New ScriptFunction(AddressOf c_read_eeprom))
        Me.MyProcessor.AddScriptNest(READOPT)
        Dim FLSHOPT As New ScriptCmd("nor_flash") 'Undocumented
        Dim cb_flash_parallel_add As New ScriptFunction(AddressOf c_norflash_parallel_add)
        FLSHOPT.Add("add", {CmdPrm.String, CmdPrm.UInteger, CmdPrm.UInteger, CmdPrm.UInteger, CmdPrm.Integer, CmdPrm.Integer, CmdPrm.Integer, CmdPrm.Integer}, cb_flash_parallel_add)
        FLSHOPT.Add("addsector", {CmdPrm.Integer, CmdPrm.Integer}, New ScriptFunction(AddressOf c_norflash_sector_add))
        Me.MyProcessor.AddScriptNest(FLSHOPT)
        Dim EMMC_CMD As New ScriptCmd("EMMC")
        EMMC_CMD.Add("extcsd_write", {CmdPrm.Integer, CmdPrm.Integer}, New ScriptFunction(AddressOf c_emmc_extcsd_write))
        Me.MyProcessor.AddScriptNest(EMMC_CMD)

        Dim VPPOPT As New ScriptCmd("vpp")
        VPPOPT.Add("help", Nothing, New ScriptFunction(AddressOf c_vpp_help))
        VPPOPT.Add("0v", Nothing, New ScriptFunction(AddressOf c_vpp_set_0v))
        VPPOPT.Add("5v", Nothing, New ScriptFunction(AddressOf c_vpp_set_5v))
        VPPOPT.Add("5.25v", Nothing, New ScriptFunction(AddressOf c_vpp_set_5v25))
        VPPOPT.Add("5.5v", Nothing, New ScriptFunction(AddressOf c_vpp_set_5v5))
        VPPOPT.Add("9v", Nothing, New ScriptFunction(AddressOf c_vpp_set_9v))
        VPPOPT.Add("10v", Nothing, New ScriptFunction(AddressOf c_vpp_set_10v))
        VPPOPT.Add("10.5v", Nothing, New ScriptFunction(AddressOf c_vpp_set_10v5))
        VPPOPT.Add("11v", Nothing, New ScriptFunction(AddressOf c_vpp_set_11v))
        VPPOPT.Add("11.5v", Nothing, New ScriptFunction(AddressOf c_vpp_set_11v5))
        VPPOPT.Add("12v", Nothing, New ScriptFunction(AddressOf c_vpp_set_12v))
        VPPOPT.Add("12.5v", Nothing, New ScriptFunction(AddressOf c_vpp_set_12v5))
        VPPOPT.Add("12.75v", Nothing, New ScriptFunction(AddressOf c_vpp_set_12v75))
        VPPOPT.Add("relay", {CmdPrm.Bool}, New ScriptFunction(AddressOf c_vpp_relay))
        VPPOPT.Add("enable", Nothing, New ScriptFunction(AddressOf c_vpp_enable))
        VPPOPT.Add("disable", Nothing, New ScriptFunction(AddressOf c_vpp_disable))
        VPPOPT.Add("discharge", Nothing, New ScriptFunction(AddressOf c_vpp_discharge))
        Me.MyProcessor.AddScriptNest(VPPOPT)

        Me.MyProcessor.AddScriptCommand("endian", {CmdPrm.String}, New ScriptFunction(AddressOf c_endian))
        Me.MyProcessor.AddScriptCommand("verify", {CmdPrm.Bool}, New ScriptFunction(AddressOf c_verify))
        Me.MyProcessor.AddScriptCommand("mode", Nothing, New ScriptFunction(AddressOf c_mode))
        Me.MyProcessor.AddScriptCommand("refresh", Nothing, New ScriptFunction(AddressOf c_refresh))
    End Sub

#Region "Memory commands"

    Private Function c_mem_name(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim sv As New ScriptVariable(CreateVarName(), DataType.String)
        sv.Value = mem_device.Name
        Return sv
    End Function

    Private Function c_mem_size(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        If (FCUSB_IF.MEM_IF.GetDevice(CInt(Index)).Size > CLng(Int32.MaxValue)) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device is larger than 2GB"}
        End If
        Dim size_value As Int32 = CInt(FCUSB_IF.MEM_IF.GetDevice(CInt(Index)).Size)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Integer)
        sv.Value = size_value
        Return sv
    End Function

    Private Function c_mem_write(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim write_result As Boolean
        Dim data_to_write() As Byte = CType(arguments(0).Value, Byte())
        Dim offset As UInt32 = CUInt(arguments(1).Value)
        Dim data_len As Int32 = data_to_write.Length
        If (arguments.Length > 2) Then data_len = CInt(arguments(2).Value)
        ReDim Preserve data_to_write(data_len - 1)
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim cb As New MemoryDeviceInstance.StatusCallback
        cb.UpdatePercent = New UpdateFunction_Progress(AddressOf Callback_UpdatePercent)
        cb.UpdateTask = New UpdateFunction_Status(AddressOf Callback_UpdateStatus)
        mem_device.Controls_Disable()
        MyDevice.USB_LEDBlink()
        SetProgress(-2)
        Try
            write_result = mem_device.WriteBytes(offset, data_to_write, FCUSB_IF.MySettings.VERIFY_WRITE, FCUSB_IF.MySettings.DISABLE_SE, cb)
            If write_result Then
                FCUSB_IF.PrintConsole("Sucessfully programmed " & data_len.ToString("N0") & " bytes")
            Else
                FCUSB_IF.PrintConsole("Memory write operation did not complete")
            End If
        Catch ex As Exception
        Finally
            mem_device.Controls_Enable()
            MyDevice.USB_LEDOn()
            SetProgress(-1) 'Will dispose of progress bar
        End Try
        Return New ScriptVariable(CreateVarName(), DataType.Bool, write_result)
    End Function

    Private Function c_mem_read(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim offset As UInt32 = CUInt(arguments(0).Value)
        Dim count As Int32 = CInt(arguments(1).Value)
        Dim display As Boolean = True
        If (arguments.Length > 2) Then display = CBool(arguments(2).Value)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
        Dim cb As New MemoryDeviceInstance.StatusCallback
        If display Then
            cb.UpdatePercent = New UpdateFunction_Progress(AddressOf Callback_UpdatePercent)
            cb.UpdateTask = New UpdateFunction_Status(AddressOf Callback_UpdateStatus)
        End If
        mem_device.Controls_Disable()
        SetProgress(-2) 'Does bar init if it does not exist
        Try
            Dim data_read() As Byte = Nothing
            data_read = mem_device.ReadBytes(offset, count, cb)
            If data_read Is Nothing Then Return New ScriptVariable(CreateVarName(), DataType.Error, "Error reading from memory device")
            sv.Value = data_read
            FCUSB_IF.PrintConsole(String.Format("{0} bytes read from memory device: {1}", {data_read.Length.ToString, mem_device.Name}))
        Catch ex As Exception
        Finally
            mem_device.Controls_Enable()
        End Try
        SetProgress(0)
        Return sv
    End Function

    Private Function c_mem_wait(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        mem_device.WaitUntilReady()
        Return Nothing
    End Function

    Private Function c_mem_readstring(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim offset As UInt32 = CUInt(arguments(0).Value)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.String)
        Dim FlashSize As UInt32 = CUInt(mem_device.Size)
        If offset + 1 > FlashSize Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Offset is greater than flash size"}
        End If
        Dim strBuilder As String = ""
        For i = offset To FlashSize - 1
            Dim flash_data() As Byte = mem_device.ReadBytes(CLng(i), 1)
            Dim b As Byte = flash_data(0)
            If b > 31 And b < 127 Then
                strBuilder &= Chr(b)
            ElseIf b = 0 Then
                Exit For
            Else
                Return Nothing 'Error
            End If
        Next
        sv.Value = strBuilder
        Return sv
    End Function

    Private Function c_mem_readverify(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim FlashAddress As UInt32 = CUInt(arguments(0).Value)
        Dim FlashLen As Int32 = CInt(arguments(1).Value)
        Dim ValidReads As Integer = 2 'We need to read at least 2 clean copies
        Dim data() As Byte = Nothing
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
        SetProgress(0)
        mem_device.Controls_Disable()
        Try
            data = ReadMemoryVerify(FlashAddress, CUInt(FlashLen), Index)
        Catch ex As Exception
        Finally
            mem_device.Controls_Enable()
            SetProgress(0)
        End Try
        If data Is Nothing Then
            FCUSB_IF.PrintConsole("Read operation failed")
            Return Nothing
        End If
        sv.Value = data
        Return sv
    End Function

    Private Class DataParityEntry
        Private InternalData() As Byte
        Private InternalMD5() As Byte

        Public Property Counter As Integer = 1

        Public ReadOnly Property MyData As Byte()
            Get
                Return InternalData
            End Get
        End Property

        Public ReadOnly Property MyMD5 As Byte()
            Get
                Return InternalMD5
            End Get
        End Property

        Sub New(data() As Byte)
            Me.InternalData = data
            Me.InternalMD5 = Security.Cryptography.MD5.Create.ComputeHash(data)
        End Sub

    End Class

    Private Function c_mem_readredundant(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim ValidReads As Integer = CInt(arguments(0).Value)
        SetProgress(0)
        mem_device.Controls_Disable()
        Try
            Dim DataSize = mem_device.Size
            FCUSB_IF.PrintConsole(String.Format("Performing read verify to validate {0} redundant copies", ValidReads))
            Dim MasterList As New List(Of DataParityEntry)
            Dim ReadCount As Integer = 0
            Do
                FCUSB_IF.PrintConsole(String.Format("Performing read operation {0}", (ReadCount + 1)))
                Dim incoming() As Byte = ReadVerify(0, DataSize, Index)
                ReadCount += 1
                If incoming Is Nothing Then
                    FCUSB_IF.PrintConsole("Not successful: read from memory device failed")
                    Return New ScriptVariable(CreateVarName(), DataType.Error)
                End If
                Dim new_entry As New DataParityEntry(incoming)
                Dim MD5Hash As String = Utilities.Bytes.ToHexString(new_entry.MyMD5)
                FCUSB_IF.PrintConsole(String.Format("Read operation complete, MD5 Hash: {0}", MD5Hash))
                Dim Found As Boolean = False
                For Each item In MasterList
                    If Utilities.ArraysMatch(item.MyMD5, new_entry.MyMD5) Then
                        item.Counter += 1
                        Found = True
                        Exit For
                    End If
                Next
                If (Not Found) Then MasterList.Add(new_entry)
                For Each item In MasterList
                    If item.Counter = ValidReads Then
                        FCUSB_IF.PrintConsole(String.Format("Success! We have {0} redundant read operations", ValidReads))
                        Return New ScriptVariable(CreateVarName(), DataType.Data, item.MyData)
                    End If
                Next
                If ReadCount = (ValidReads * 2) Then
                    FCUSB_IF.PrintConsole(String.Format("Not successful: we read {0} times without enough matching sets of data", ReadCount))
                    Return New ScriptVariable(CreateVarName(), DataType.Error)
                End If
            Loop
        Catch ex As Exception
        Finally
            mem_device.Controls_Enable()
            SetProgress(0)
        End Try
        Return Nothing
    End Function

    Private Function c_mem_sectorcount(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim sector_count As Int32 = CInt(mem_device.GetSectorCount)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Integer)
        sv.Value = sector_count
        Return sv
    End Function

    Private Function c_mem_sectorsize(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim sector_int As Int32 = CInt(arguments(0).Value)
        Dim sector_size As Integer = mem_device.GetSectorSize(sector_int)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Integer)
        sv.Value = sector_size
        Return sv
    End Function

    Private Function c_mem_erasesector(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Dim mem_sector As Int32 = CInt(arguments(0).Value)
        Dim erase_success = mem_device.EraseSector(mem_sector)
        Dim target_addr As Long = mem_device.GetSectorAddress(mem_sector)
        Dim target_area As String = "0x" & Hex(target_addr).PadLeft(8, "0"c) & " to 0x" & Hex(target_addr + mem_device.GetSectorSize(mem_sector) - 1).PadLeft(8, "0"c)
        If erase_success Then
            FCUSB_IF.PrintConsole("Successfully erased sector index: " & mem_sector & " (" & target_area & ")")
        Else
            FCUSB_IF.PrintConsole("Failed to erase sector index: " & mem_sector & " (" & target_area & ")")
        End If
        mem_device.Controls_Refresh()
        mem_device.ReadMode()
        Return Nothing
    End Function

    Private Function c_mem_erasebulk(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Memory device not connected"}
        End If
        Try
            FCUSB_IF.MEM_IF.GetDevice(CInt(Index)).Controls_Disable()
            mem_device.EraseFlash()
        Catch ex As Exception
        Finally
            FCUSB_IF.MEM_IF.GetDevice(CInt(Index)).Controls_Enable()
        End Try
        Return Nothing
    End Function

    Private Function c_mem_exist(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        If mem_device Is Nothing Then
            sv.Value = False
        Else
            sv.Value = True
        End If
        Return sv
        Return Nothing
    End Function

#End Region

#Region "NAND commands"

    Private Function c_nand_writepage(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not FCUSB_IF.Mode = DeviceMode.PNAND) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in Parallel NAND mode"}
        End If
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND memory device not connected"}
        End If
        Dim NAND_Device As G_NAND = CType(mem_device.PRG_IF, PNAND_Programmer).MyFlashDevice
        Dim input_data() As Byte = CType(arguments(0).Value, Byte())
        Dim page_index As Int32 = CInt(arguments(1).Value)
        Dim area As FlashArea = FlashArea.Main
        If (arguments.Length > 2) Then
            Dim area_int As Int32 = CInt(arguments(2).Value)
            Select Case area_int
                Case 0
                    area = FlashArea.Main
                Case 1
                    area = FlashArea.NAND_OOB
                Case 2
                    area = FlashArea.NAND_ALL
                Case Else
                    Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND area value is not valid"}
            End Select
        End If
        Dim page_offset As Int32 = 0
        If (arguments.Length > 3) Then
            page_offset = CInt(arguments(3).Value)
        End If
        Dim NAND_IF As PNAND_Programmer = CType(mem_device.PRG_IF, PNAND_Programmer)
        Dim operation_result As Boolean = NAND_IF.WritePage(page_index, input_data, area, page_offset)
        If operation_result Then Return Nothing 'No Error
        Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND WritePage operation was not successful"}
    End Function

    Private Function c_nand_getfeature(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not FCUSB_IF.Mode = DeviceMode.PNAND) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in Parallel NAND mode"}
        End If
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND memory device not connected"}
        End If
        Dim NAND_IF As PNAND_Programmer = CType(mem_device.PRG_IF, PNAND_Programmer)
        Dim feat_addr As Integer = CType(arguments(0).Value, Integer)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Integer)
        sv.Value = NAND_IF.NAND_GetFeature(CByte(feat_addr And 255))
        Return sv
    End Function

    Private Function c_nand_setfeature(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not FCUSB_IF.Mode = DeviceMode.PNAND) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in Parallel NAND mode"}
        End If
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND memory device not connected"}
        End If
        Dim NAND_IF As PNAND_Programmer = CType(mem_device.PRG_IF, PNAND_Programmer)
        Dim feat_addr As Integer = CType(arguments(0).Value, Integer)
        Dim feat_value As Integer = CType(arguments(1).Value, Integer)
        NAND_IF.NAND_SetFeature(CByte(feat_addr And 255), CByte(feat_value And 255))
        Return Nothing
    End Function

    Private Function c_nand_otp_read(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not FCUSB_IF.Mode = DeviceMode.PNAND) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in Parallel NAND mode"}
        End If
        Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(CInt(Index))
        If mem_device Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND memory device not connected"}
        End If
        Dim NAND_IF As PNAND_Programmer = CType(mem_device.PRG_IF, PNAND_Programmer)
        Dim otp_data() As Byte = NAND_IF.ReadOTP()
        If otp_data Is Nothing OrElse otp_data.Length = 0 Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "NAND memory OTP command failed"}
        Else
            Return New ScriptVariable(CreateVarName(), DataType.Data, otp_data)
        End If
    End Function

#End Region

#Region "SPI commands"

    Private Function c_spi_writeenable(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim current_if() As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevices()
        If current_if Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "A SPI/QSPI memory device must be connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Or FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
            Dim SPI_IF As SPI.SPI_Programmer = CType(current_if(0).PRG_IF, SPI.SPI_Programmer)
            SPI_IF.SPIBUS_WriteEnable()
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
            Dim SQI_IF As SPI.SQI_Programmer = CType(current_if(0).PRG_IF, SPI.SQI_Programmer)
            SQI_IF.SQIBUS_WriteEnable()
        End If
        Return Nothing
    End Function

    Private Function c_spi_clock(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim clock_int As Int32 = CInt(arguments(0).Value)
        FCUSB_IF.MySettings.SPI_CLOCK_MAX = CType(clock_int, SPI.SPI_SPEED)
        If (FCUSB_IF.MySettings.SPI_CLOCK_MAX < SPI.SPI_SPEED.MHZ_1) Then FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_1
        Return Nothing
    End Function

    Private Function c_spi_mode(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim mode_int As Int32 = CInt(arguments(0).Value)
        Select Case mode_int
            Case 0
                FCUSB_IF.MySettings.SPI_MODE = SPI.SPI_CLOCK_POLARITY.SPI_MODE_0
            Case 1
                FCUSB_IF.MySettings.SPI_MODE = SPI.SPI_CLOCK_POLARITY.SPI_MODE_1
            Case 2
                FCUSB_IF.MySettings.SPI_MODE = SPI.SPI_CLOCK_POLARITY.SPI_MODE_2
            Case 3
                FCUSB_IF.MySettings.SPI_MODE = SPI.SPI_CLOCK_POLARITY.SPI_MODE_3
        End Select
        Return Nothing
    End Function

    Private Function c_spi_database(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim DisplayJedecID As Boolean = False
        If arguments.Length = 1 Then
            DisplayJedecID = CBool(arguments(0).Value)
        End If
        FCUSB_IF.PrintConsole("The internal Flash database consists of " & FCUSB_IF.MyDatabase.FlashDB.Count & " devices")
        For Each mem_entry In FCUSB_IF.MyDatabase.FlashDB
            If mem_entry.FLASH_TYPE = FlashMemory.MemoryType.SERIAL_NOR Then
                Dim size_str As String = ""
                Dim size_int As UInt32 = CUInt(mem_entry.FLASH_SIZE)
                If (size_int < 128) Then
                    size_str = (size_int / 8) & "bits"
                ElseIf (size_int < 131072) Then
                    size_str = (size_int / 128) & "Kbits"
                Else
                    size_str = (size_int / 131072) & "Mbits"
                End If
                If DisplayJedecID Then
                    Dim jedec_str As String = Hex(mem_entry.MFG_CODE).PadLeft(2, "0"c) & Hex(mem_entry.ID1).PadLeft(4, "0"c)
                    If (jedec_str = "000000") Then
                        FCUSB_IF.PrintConsole(mem_entry.NAME & " (" & size_str & ") EEPROM")
                    Else
                        FCUSB_IF.PrintConsole(mem_entry.NAME & " (" & size_str & ") JEDEC: 0x" & jedec_str)
                    End If
                Else
                    FCUSB_IF.PrintConsole(mem_entry.NAME & " (" & size_str & ")")
                End If
            End If
        Next
        FCUSB_IF.PrintConsole("SPI Flash database list complete")
        Return Nothing
    End Function

    Private Function c_spi_getsr(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
        Else
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in SPI/QUAD operation mode"}
        End If
        Dim bytes_to_read As Int32 = 1
        If arguments.Length > 0 Then bytes_to_read = CInt(arguments(0).Value)
        Dim current_if() As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevices()
        If current_if Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "A SPI/QSPI memory device must be connected"}
        End If
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
        If FCUSB_IF.Mode = DeviceMode.SPI Or FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
            Dim SPI_IF As SPI.SPI_Programmer = CType(current_if(0).PRG_IF, SPI.SPI_Programmer)
            sv.Value = SPI_IF.ReadStatusRegister(bytes_to_read)
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
            Dim SQI_IF As SPI.SQI_Programmer = CType(current_if(0).PRG_IF, SPI.SQI_Programmer)
            sv.Value = SQI_IF.ReadStatusRegister(bytes_to_read)
        End If
        Return sv
    End Function

    Private Function c_spi_setsr(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
        Else
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in SPI/QUAD operation mode"}
        End If
        Dim current_if() As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevices()
        If current_if Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "A SPI/QSPI memory device must be connected"}
        End If
        Dim data_out() As Byte = CType(arguments(0).Value, Byte())
        If FCUSB_IF.Mode = DeviceMode.SPI Or FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
            Dim SPI_IF As SPI.SPI_Programmer = CType(current_if(0).PRG_IF, SPI.SPI_Programmer)
            SPI_IF.WriteStatusRegister(data_out)
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
            Dim SQI_IF As SPI.SQI_Programmer = CType(current_if(0).PRG_IF, SPI.SQI_Programmer)
            SQI_IF.WriteStatusRegister(data_out)
        End If
        Return Nothing
    End Function

    Private Function c_spi_writeread(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
        Else
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in SPI/QUAD operation mode"}
        End If
        Dim current_if() As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevices()
        If current_if Is Nothing Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "A SPI/QSPI memory device must be connected"}
        End If
        Dim DataToWrite() As Byte = CType(arguments(0).Value, Byte())
        Dim ReadBack As Int32 = 0
        If arguments.Length = 2 Then ReadBack = CInt(arguments(1).Value)
        If FCUSB_IF.Mode = DeviceMode.SPI Or FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
            Dim SPI_IF As SPI.SPI_Programmer = CType(current_if(0).PRG_IF, SPI.SPI_Programmer)
            If ReadBack = 0 Then
                Dim bytes_count As Integer = SPI_IF.SPIBUS_WriteRead(DataToWrite)
                If (bytes_count = -1) Then Return New ScriptVariable(CreateVarName(), DataType.Error, "SPI Communication Error")
            Else
                Dim return_data(ReadBack - 1) As Byte
                Dim bytes_count As Integer = SPI_IF.SPIBUS_WriteRead(DataToWrite, return_data)
                If (bytes_count = -1) Then Return New ScriptVariable(CreateVarName(), DataType.Error, "SPI Communication Error")
                Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
                sv.Value = return_data
                Return sv
            End If
        ElseIf FCUSB_IF.Mode = DeviceMode.SQI Then
            Dim SQI_IF As SPI.SQI_Programmer = CType(current_if(0).PRG_IF, SPI.SQI_Programmer)
            If ReadBack = 0 Then
                SQI_IF.SQIBUS_WriteRead(DataToWrite)
            Else
                Dim return_data(ReadBack - 1) As Byte
                SQI_IF.SQIBUS_WriteRead(DataToWrite, return_data)
                Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
                sv.Value = return_data
                Return sv
            End If
        End If
        Return Nothing
    End Function

    Private Function c_spi_raw(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Then
        Else
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in SPI NOR FLASH mode"}
        End If
        Dim DataToWrite() As Byte = CType(arguments(0).Value, Byte())
        Dim BytesToWrite As Integer = DataToWrite.Length
        Dim BytesToRead As Integer = 0
        If arguments.Length = 2 Then BytesToRead = CInt(arguments(1).Value)
        Dim SPI_IF As New SPI.SPI_Programmer(FCUSB_IF, MyDevice)
        Dim max_speed = SPI_IF.GetMaxSpeed(FCUSB_IF.MySettings.SPI_CLOCK_MAX)
        SPI_IF.SPIBUS_Setup(max_speed, FCUSB_IF.MySettings.SPI_MODE)
        If BytesToRead = 0 Then
            Dim bytes_count As Integer = SPI_IF.SPIBUS_WriteRead(DataToWrite)
            If (bytes_count = -1) Then Return New ScriptVariable(CreateVarName(), DataType.Error, "SPI Communication Error")
        Else
            Dim return_data(BytesToRead - 1) As Byte
            Dim bytes_count As Integer = SPI_IF.SPIBUS_WriteRead(DataToWrite, return_data)
            If (bytes_count = -1) Then Return New ScriptVariable(CreateVarName(), DataType.Error, "SPI Communication Error")
            Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
            sv.Value = return_data
            Return sv
        End If
        Return Nothing
    End Function

    Private Function c_spi_prog(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If FCUSB_IF.Mode = DeviceMode.SPI Then
        ElseIf FCUSB_IF.Mode = DeviceMode.SPI_EEPROM Then
        Else
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in SPI/QUAD operation mode"}
        End If
        Dim state As UInt32 = CUInt(arguments(0).Value)
        If Not state = 1 Then state = 0 'Force either 0 or 1
        MyDevice.USB_CONTROL_MSG_OUT(USBREQ.SPI_PROG, Nothing, state)
        Return Nothing
    End Function

#End Region

#Region "Microwire"

    Private Function c_mw_prog(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not FCUSB_IF.Mode = DeviceMode.Microwire Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in Microwire operation mode"}
        ElseIf Not MyDevice.IS_CONNECTED Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim state As UInt32 = CUInt(arguments(0).Value)
        If Not state = 1 Then state = 0 'Force either 0 or 1
        MyDevice.USB_CONTROL_MSG_OUT(USBREQ.SPI_PROG, Nothing, state) 'Compatible in MW mode
        Return Nothing
    End Function

#End Region

#Region "JTAG"

    Private Function c_jtag_idcode(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.UInteger)
        If MyJTAG.Devices.Count = 0 Then
            FCUSB_IF.PrintConsole("Error: no JTAG devices detected")
        Else
            Dim current_index As Integer = MyJTAG.Chain_SelectedIndex
            sv.Value = MyJTAG.Devices(current_index).IDCODE
        End If
        Return sv
    End Function

    Private Function c_jtag_config(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If arguments.Length = 1 Then
            Select Case CStr(arguments(0).Value).ToUpper
                Case "MIPS"
                    MyJTAG.Configure(JTAG.PROCESSOR.MIPS)
                Case "ARM"
                    MyJTAG.Configure(JTAG.PROCESSOR.ARM)
                Case Else
                    Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Unknown mode: " & CStr(arguments(0).Value)}
            End Select
        Else
            MyJTAG.Configure(JTAG.PROCESSOR.NONE)
        End If
        Return Nothing
    End Function

    Private Function c_jtag_select(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim select_index As Integer = CInt(arguments(0).Value)
        If MyJTAG.Chain_IsValid Then
            MyJTAG.Chain_Select(CInt(Index))
            Return New ScriptVariable(CreateVarName(), DataType.Bool, True)
        Else
            FCUSB_IF.PrintConsole("JTAG chain is not valid, not all devices have BSDL loaded")
        End If
        Return New ScriptVariable(CreateVarName(), DataType.Bool, False)
    End Function

    Private Function c_jtag_print(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.Chain_Print()
        Return Nothing
    End Function

    Private Function c_jtag_clear(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.Chain_Clear()
        Return Nothing
    End Function

    Private Function c_jtag_set(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim jtag_device_index As Int32 = CInt(arguments(0).Value)
        Dim bsdl_name As String = CStr(arguments(1).Value)
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If MyJTAG.Chain_Set(jtag_device_index, bsdl_name) Then
            FCUSB_IF.PrintConsole("Successful set chain index " & jtag_device_index.ToString & " to " & bsdl_name)
        Else
            FCUSB_IF.PrintConsole("Error: unable to find internal BSDL device with name " & bsdl_name)
        End If
        Return Nothing
    End Function

    Private Function c_jtag_add(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim bsdl_lib As String = CStr(arguments(0).Value)
        If MyJTAG.Chain_Add(bsdl_lib) Then
            FCUSB_IF.PrintConsole("Successful added BSDL to JTAG chain")
        Else
            FCUSB_IF.PrintConsole("Error: BSDL library " & bsdl_lib & " not found")
        End If
        Return Nothing
    End Function

    Private Function c_jtag_validate(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If MyJTAG.Chain_Validate() Then
            FCUSB_IF.PrintConsole("JTAG chain is valid")
        Else
            FCUSB_IF.PrintConsole("JTAG chain is invalid")
        End If
        Return Nothing
    End Function

    Private Function c_jtag_control(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim control_value As UInt32 = CUInt(arguments(0).Value)
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim j As BSDL_DEF = MyJTAG.Chain_Get(MyJTAG.Chain_SelectedIndex)
        If j IsNot Nothing Then
            Dim result As UInt32 = MyJTAG.AccessDataRegister32(j.MIPS_CONTROL, control_value)
            FCUSB_IF.PrintConsole("JTAT CONTROL command issued: 0x" & Hex(control_value) & " result: 0x" & Hex(result))
            Dim sv As New ScriptVariable(CreateVarName(), DataType.UInteger)
            sv.Value = result
            Return sv
        End If
        Return Nothing
    End Function

    Private Function c_jtag_memoryinit(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim flash_type As String = CStr(arguments(0).Value)
        Dim new_dev As MemoryDeviceInstance = Nothing
        Select Case flash_type.ToUpper
            Case "CFI"
                Dim base_address As UInt32 = CUInt(arguments(1).Value)
                FCUSB_IF.PrintResourceManger("jtag_cfi_attempt_detect", Hex(base_address).PadLeft(8, "0"c))
                Dim m As MemoryDeviceUSB = CreateProgrammer(FCUSB_IF, MyDevice)
                AddHandler m.PrintConsole, AddressOf PrintConsole
                AddHandler m.SetProgress, AddressOf SetProgress
                DirectCast(m, PARALLEL_NOR_JTAG).BASE_ADDR = base_address
                If DirectCast(m, PARALLEL_NOR_JTAG).DeviceInit() Then
                    RaiseEvent Connected_Event(m, 16384, new_dev)
                Else
                    FCUSB_IF.PrintResourceManger("jtag_cfi_no_detect")
                End If
            Case "SPI"
                Dim mem_t = CUInt(arguments(1).Value)
                FCUSB_IF.PrintResourceManger("jtag_spi_attempt_detect")
                Dim m As MemoryDeviceUSB = CreateProgrammer(FCUSB_IF, MyDevice)
                AddHandler m.PrintConsole, AddressOf PrintConsole
                AddHandler m.SetProgress, AddressOf SetProgress
                DirectCast(m, SPI_NOR_JTAG).SPI_MEM_TYPE = CType(mem_t, JTAG_SPI.JTAG_SPI_Type)
                If DirectCast(m, SPI_NOR_JTAG).DeviceInit() Then
                    RaiseEvent Connected_Event(m, 16384, new_dev)
                Else
                    FCUSB_IF.PrintResourceManger("jtag_spi_no_detect") '"Error: unable to detect SPI flash device over JTAG"
                End If
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Error in JTAG.MemoryInit: device type not specified"}
        End Select
        If new_dev IsNot Nothing Then
            Return New ScriptVariable(CreateVarName(), DataType.UInteger) With {.Value = (FCUSB_IF.MEM_IF.DeviceCount - 1)}
        Else
            FCUSB_IF.PrintConsole("JTAG.MemoryInit: failed to create new memory device interface")
        End If
        Return Nothing
    End Function

    Private Function c_jtag_debug(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim enable As Boolean = CBool(arguments(0).Value)
        If enable Then
            MyJTAG.EJTAG_Debug_Enable()
        Else
            MyJTAG.EJTAG_Debug_Disable()
        End If
        Return Nothing
    End Function

    Private Function c_jtag_cpureset(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.EJTAG_Reset()
        Return Nothing
    End Function

    Private Function c_jtag_runsvf(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        SetProgress(0)
        RemoveHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        AddHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        FCUSB_IF.PrintConsole("Running SVF file in internal JTAG SVF player")
        Dim DataBytes() As Byte = CType(arguments(0).Value, Byte())
        Dim FileStr() As String = Utilities.Bytes.ToCharStringArray(DataBytes)
        Dim result As Boolean = MyJTAG.JSP.RunFile_SVF(FileStr)
        If result Then
            FCUSB_IF.PrintConsole("SVF file successfully played")
        Else
            FCUSB_IF.PrintConsole("Error playing the SVF file")
        End If
        SetProgress(0)
        RemoveHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = result
        Return sv
    End Function

    Private Function c_jtag_runxsvf(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        SetProgress(0)
        RemoveHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        AddHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        FCUSB_IF.PrintConsole("Running XSVF file in internal JTAG XSVF player")
        Dim DataBytes() As Byte = CType(arguments(0).Value, Byte())
        Dim result As Boolean = MyJTAG.JSP.RunFile_XSVF(DataBytes)
        If result Then
            FCUSB_IF.PrintConsole("XSVF file successfully played")
        Else
            FCUSB_IF.PrintConsole("Error playing the XSVF file")
        End If
        SetProgress(0)
        RemoveHandler MyJTAG.JSP.SetProgress, AddressOf SetProgress
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = result
        Return sv
    End Function

    Private Function c_jtag_shiftdr(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim exit_mode As Boolean = True
        Dim data_in() As Byte = CType(arguments(0).Value, Byte())
        Dim bit_count As Integer = CInt(arguments(1).Value)
        Dim data_out() As Byte = Nothing
        If arguments.Length = 3 Then exit_mode = CBool(arguments(1).Value)
        MyJTAG.JSP_ShiftDR(data_in, data_out, CUShort(bit_count), exit_mode)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
        sv.Value = data_out
        Return sv
    End Function

    Private Function c_jtag_shiftir(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim exit_mode As Boolean = True
        Dim data_in() As Byte = CType(arguments(0).Value, Byte())
        If arguments.Length = 2 Then exit_mode = CBool(arguments(1).Value)
        Dim ir_size As Int16 = CShort(MyJTAG.GetSelected_IRLength())
        MyJTAG.JSP_ShiftIR(data_in, Nothing, ir_size, exit_mode)
        Return Nothing
    End Function

    Private Function c_jtag_shiftout(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim tdi_data() As Byte = CType(arguments(0).Value, Byte())
        Dim bit_count As Integer = CInt(arguments(1).Value)
        Dim exit_tms As Boolean = True
        If arguments.Length = 3 Then exit_tms = CBool(arguments(2).Value)
        Dim tdo_data() As Byte = Nothing
        MyJTAG.ShiftTDI(CUInt(bit_count), tdi_data, tdo_data, exit_tms)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
        sv.Value = tdo_data
        Return sv
    End Function

    Private Function c_jtag_tapreset(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        MyJTAG.Reset_StateMachine()
        Return Nothing
    End Function

    Private Function c_jtag_write32(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim addr32 As UInt32 = CUInt(arguments(0).Value)
        Dim data As UInt32 = CUInt(arguments(1).Value)
        MyJTAG.WriteMemory(addr32, data, DATA_WIDTH.Word)
        Return Nothing
    End Function

    Private Function c_jtag_read32(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim addr32 As UInt32 = CUInt(arguments(0).Value)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.UInteger)
        sv.Value = MyJTAG.ReadMemory(addr32, DATA_WIDTH.Word)
        Return sv
    End Function

    Private Function c_jtag_state(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        If Not MyJTAG.Chain_IsValid Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG operations are not currently valid"}
        End If
        Dim state_str As String = CStr(arguments(0).Value)
        Select Case state_str.ToUpper
            Case "RunTestIdle".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.RunTestIdle)
            Case "Select_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Select_DR)
            Case "Capture_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Capture_DR)
            Case "Shift_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Shift_DR)
            Case "Exit1_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Exit1_DR)
            Case "Pause_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Pause_DR)
            Case "Exit2_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Exit2_DR)
            Case "Update_DR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Update_DR)
            Case "Select_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Select_IR)
            Case "Capture_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Capture_IR)
            Case "Shift_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Shift_IR)
            Case "Exit1_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Exit1_IR)
            Case "Pause_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Pause_IR)
            Case "Exit2_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Exit2_IR)
            Case "Update_IR".ToUpper
                MyJTAG.TAP_GotoState(JTAG_MACHINE_STATE.Update_IR)
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "JTAG.State: unknown state: " & state_str}
        End Select
        Return Nothing
    End Function

    Private Function c_jtag_graycode(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim use_reserve As Boolean = False
        Dim table_ind As Integer = CInt(arguments(0).Value)
        If arguments.Length = 2 Then use_reserve = CBool(arguments(1).Value)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.UInteger)
        Utilities.CreateGrayCodeTable()
        If use_reserve Then
            sv.Value = Utilities.gray_code_table_reverse(table_ind)
        Else
            sv.Value = Utilities.gray_code_table(table_ind)
        End If
        Return sv
    End Function
    'Undocumented. This is for setting delays on FCUSB Classic EJTAG firmware
    Private Function c_jtag_setdelay(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim dev_ind As Int32 = CInt(arguments(0).Value)
        Dim delay_val As UInt32 = CUInt(CInt(arguments(1).Value))
        Select Case dev_ind
            Case 1 'Intel
                MyDevice.USB_CONTROL_MSG_OUT(USBREQ.JTAG_SET_OPTION, Nothing, (delay_val << 16) + 1UI)
            Case 2 'AMD
                MyDevice.USB_CONTROL_MSG_OUT(USBREQ.JTAG_SET_OPTION, Nothing, (delay_val << 16) + 2UI)
            Case 3 'DMA
                MyDevice.USB_CONTROL_MSG_OUT(USBREQ.JTAG_SET_OPTION, Nothing, (delay_val << 16) + 3UI)
        End Select
        Return Nothing
    End Function

    Private Function c_jtag_exitstate(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim exit_state As Boolean = CBool(arguments(0).Value)
        MyJTAG.JSP.ExitStateMachine = exit_state
        If exit_state Then
            FCUSB_IF.PrintConsole("SVF exit to test-logic-reset enabled")
        Else
            FCUSB_IF.PrintConsole("SVF exit to test-logic-reset disabled")
        End If
        Return Nothing
    End Function

    Private Function c_jtag_epc2_read(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        SetProgress(0)
        Dim cbProgress As New JTAG_IF.EPC2_ProgressCallback(AddressOf SetProgress)
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim e_data() As Byte = MyJTAG.EPC2_ReadBinary(cbProgress)
        SetProgress(0)
        If e_data IsNot Nothing Then
            Dim sv As New ScriptVariable(CreateVarName(), DataType.Data)
            sv.Value = e_data
            Return sv
        End If
        Return Nothing
    End Function

    Private Function c_jtag_epc2_write(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim BootData() As Byte = CType(arguments(0).Value, Byte())
        Dim CfgData() As Byte = CType(arguments(1).Value, Byte())
        SetProgress(0)
        Dim cbProgress As New JTAG_IF.EPC2_ProgressCallback(AddressOf SetProgress)
        Dim result As Boolean = MyJTAG.EPC2_WriteBinary(BootData, CfgData, cbProgress)
        SetProgress(0)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = result
        Return sv
    End Function

    Private Function c_jtag_epc2_erase(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim e_result As Boolean = MyJTAG.EPC2_Erase()
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = e_result
        Return sv
    End Function

#End Region

#Region "BSDL"

    Private Function c_bsdl_new(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Try
            Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
            Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
            Dim mfg_name As String = CStr(arguments(0).Value)
            Dim part_name As String = CStr(arguments(1).Value)
            Dim package As String = ""
            If arguments.Length = 3 Then package = CStr(arguments(2).Value)
            Dim index_created As Integer = MyJTAG.BSDL_Add(mfg_name, part_name, package)
            Return New ScriptVariable(CreateVarName(), DataType.Integer, index_created)
        Catch ex As Exception
        End Try
        Return Nothing
    End Function

    Private Function c_bsdl_find(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim part_name As String = CStr(arguments(0).Value)
        Dim package As String = ""
        If arguments.Length = 2 Then package = CStr(arguments(1).Value)
        Dim lib_ind As Integer = MyJTAG.BSDL_Find(part_name, package)
        Return New ScriptVariable(CreateVarName(), DataType.Integer, lib_ind)
    End Function

    Private Function c_bsdl_param(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim param_name As String = CStr(arguments(0).Value)
        Dim param_value As UInt32 = CUInt(arguments(1).Value)
        Dim result As Boolean = MyJTAG.BSDL_SetParamater(Index, param_name, param_value)
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

#End Region

#Region "Boundary Scan Programmer"

    Private Function c_bsp_setup(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not MyDevice.HWBOARD = FCUSB_BOARD.Professional_PCB5 Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is only supported for FlashcatUSB Professional"}
        End If
        If Not FCUSB_IF.MySettings.OPERATION_MODE = DeviceMode.JTAG Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is only supported when in JTAG mode"}
        End If
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.BoundaryScan_Setup()
        Return Nothing
    End Function

    Private Function c_bsp_init(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim result As Boolean = MyJTAG.BoundaryScan_Init()
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = result
        Return sv
    End Function

    Private Function c_bsp_addpin(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim pin_name As String = CStr(arguments(0).Value)
        Dim pin_output As Int16 = CShort(CInt(arguments(1).Value)) 'cell associated with the bidir or output cell
        Dim pin_control As Int16 = CShort(CInt(arguments(2).Value))  'cell associated with the control register bit
        Dim pin_input As Int16 = -1US 'cell associated with the input cell when output cell is not bidir
        If arguments.Length = 4 Then
            pin_input = CShort(CInt(arguments(3).Value))
        End If
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.BoundaryScan_AddPin(pin_name, pin_output, pin_control, pin_input)
        Return Nothing
    End Function

    Private Function c_bsp_setbsr(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim pin_output As Int16 = CShort(CInt(arguments(0).Value))
        Dim pin_control As Int16 = CShort(CInt(arguments(1).Value))
        Dim pin_level As Boolean = CBool(arguments(2).Value)
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.BoundaryScan_SetBSR(pin_output, pin_control, pin_level)
        Return Nothing
    End Function

    Private Function c_bsp_writebsr(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        MyJTAG.BoundaryScan_WriteBSR()
        Return Nothing
    End Function

    Private Function c_bsp_detect(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        Dim MyJTAG = Me.FCUSB_IF.GetJTAG(MyDevice)
        Dim result As Boolean = MyJTAG.BoundaryScan_Detect()
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Bool)
        sv.Value = result
        Return sv
    End Function

#End Region

#Region "LOAD"

    Friend Function c_load_firmware(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Select Case MyDevice.HWBOARD
            Case USB.FCUSB_BOARD.Professional_PCB5
            Case USB.FCUSB_BOARD.Mach1
            Case USB.FCUSB_BOARD.NotSupported
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Only available for PRO or MACH1"}
        End Select
        MyDevice.USB_CONTROL_MSG_OUT(USBREQ.FW_REBOOT, Nothing, &HFFFFFFFFUI)
        Return Nothing
    End Function

    Friend Function c_load_logic(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Select Case MyDevice.HWBOARD
            Case USB.FCUSB_BOARD.Professional_PCB5
                Dim Logic As New FlashcatLogic(FCUSB_IF, MyDevice)
                MyDevice.LOGIC_SetVersion(&HFFFFFFFFUI)
                Logic.FCUSBPRO_LoadBitstream(FCUSB_IF.MySettings.VOLT_SELECT)
            Case USB.FCUSB_BOARD.Mach1
                Dim Logic As New FlashcatLogic(FCUSB_IF, MyDevice)
                MyDevice.LOGIC_SetVersion(&HFFFFFFFFUI)
                Logic.MACH1_Init(FCUSB_IF.MySettings.VOLT_SELECT)
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Only available for PRO or MACH1"}
        End Select
        Return Nothing
    End Function
    'Performs an erase of the logic
    Friend Function c_load_erase(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Select Case MyDevice.HWBOARD
            Case USB.FCUSB_BOARD.Mach1
                Dim Logic As New FlashcatLogic(FCUSB_IF, MyDevice)
                Logic.MACH1_EraseLogic()
        End Select
        Return Nothing
    End Function

    Friend Function c_load_bootloader(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim bl_data() As Byte = CType(arguments(0).Value, Byte())
        If bl_data IsNot Nothing AndAlso bl_data.Length > 0 Then
            If MyDevice.BootloaderUpdate(bl_data) Then
                FCUSB_IF.PrintConsole("Bootloader successfully updated")
                MyDevice.USB_CONTROL_MSG_OUT(USB.USBREQ.FW_REBOOT, Nothing, &HFFFFFFFFUI)
            Else
                FCUSB_IF.PrintConsole("Bootloader update was not successful")
            End If
        Else
            FCUSB_IF.PrintConsole("Error: Load.Bootloader requires data variable with valid data")
        End If
        Return Nothing
    End Function
    'This allows you to write up to 64 bytes into the EEPROM (ATMEGA32u2/u4)
    Friend Function c_load_eeprom(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim result As Boolean = False
        Select Case MyDevice.HWBOARD
            Case FCUSB_BOARD.Classic
            Case FCUSB_BOARD.XPORT_PCB2
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error, "Only available for Classic")
        End Select
        Dim bl_data() As Byte = CType(arguments(0).Value, Byte())
        Dim eeprom_addr As UInt32 = 0
        If bl_data IsNot Nothing AndAlso bl_data.Length > 0 AndAlso bl_data.Length <= 64 Then
            'If Not bl_data.Length = 64 Then ReDim Preserve bl_data(63)
            result = MyDevice.USB_CONTROL_MSG_OUT(USBREQ.EEPROM_WR, bl_data, eeprom_addr)
        Else
            FCUSB_IF.PrintConsole("Error: Load.EEPROM requires data variable data (1-64 bytes)")
        End If
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Friend Function c_load_unique(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Dim result As Boolean = False
        Select Case MyDevice.HWBOARD
            Case FCUSB_BOARD.Mach1
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error, "Only available for MACH1")
        End Select
        Dim unique_id(15) As Byte
        MyDevice.USB_CONTROL_MSG_IN(USBREQ.READ_UID, unique_id)
        Return New ScriptVariable(CreateVarName(), DataType.Data, unique_id)
    End Function

#End Region

#Region "READ"
    'This allows you to read up to 64 bytes from the EEPROM (ATMEGA32u2/u4)
    Friend Function c_read_eeprom(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        Select Case MyDevice.HWBOARD
            Case USB.FCUSB_BOARD.Classic
            Case USB.FCUSB_BOARD.XPORT_PCB2
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Only available for Classic"}
        End Select
        Dim size As Integer = 64
        Dim eeprom_addr As UInt32 = 0
        If arguments.Length > 0 Then size = CType(arguments(0).Value, Integer)
        Dim eeprom(size - 1) As Byte
        Dim result As Boolean = MyDevice.USB_CONTROL_MSG_IN(USBREQ.EEPROM_RD, eeprom, (CUInt(size) << 16) Or eeprom_addr)
        If Not result Then Return New ScriptVariable("ERROR", DataType.Error, "Unable to read EEPROM")
        Return New ScriptVariable(CreateVarName(), DataType.Data, eeprom)
    End Function

#End Region

#Region "VPP"

    Private Function c_vpp_help(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (MyDevice.HW_VERSION = 2.2F OrElse MyDevice.HW_VERSION = 2.3F) Then
            FCUSB_IF.PrintConsole("Compatible VPP commands:")
            FCUSB_IF.PrintConsole("vpp.0v                 # Set voltage to 0v")
            FCUSB_IF.PrintConsole("vpp.5v                 # Set voltage to 5v")
            FCUSB_IF.PrintConsole("vpp.12v                # Set voltage to 12v")
            FCUSB_IF.PrintConsole("vpp.relay(true/false)  # Turns on/off A9 relay")
            FCUSB_IF.PrintConsole("vpp.enable             # Enables VPP charge pump")
            FCUSB_IF.PrintConsole("vpp.disable            # Disables VPP charge pump")
            FCUSB_IF.PrintConsole("vpp.discharge          # Enables Quick Output Discharge feature")
        ElseIf (MyDevice.HW_VERSION = 2.4F) Then
            FCUSB_IF.PrintConsole("Compatible VPP commands:")
            FCUSB_IF.PrintConsole("vpp.0v                 # Set voltage to 0v")
            FCUSB_IF.PrintConsole("vpp.5v                 # Set voltage to 5v")
            FCUSB_IF.PrintConsole("vpp.5.25v              # Set voltage to 5.25v")
            FCUSB_IF.PrintConsole("vpp.5.5v               # Set voltage to 5.5v")
            FCUSB_IF.PrintConsole("vpp.9v                 # Set voltage to 9v")
            FCUSB_IF.PrintConsole("vpp.10v                # Set voltage to 10v")
            FCUSB_IF.PrintConsole("vpp.10.5v              # Set voltage to 10.5v")
            FCUSB_IF.PrintConsole("vpp.11v                # Set voltage to 11v")
            FCUSB_IF.PrintConsole("vpp.11.5v              # Set voltage to 11.5v")
            FCUSB_IF.PrintConsole("vpp.12v                # Set voltage to 12v")
            FCUSB_IF.PrintConsole("vpp.12.5v              # Set voltage to 12.5v")
            FCUSB_IF.PrintConsole("vpp.12.75v             # Set voltage to 12.75v")
            FCUSB_IF.PrintConsole("vpp.relay(true/false)  # Turns on/off A9 relay")
            FCUSB_IF.PrintConsole("vpp.enable             # Enables VPP load switch")
            FCUSB_IF.PrintConsole("vpp.disable            # Disables VPP load switch")
            FCUSB_IF.PrintConsole("vpp.discharge          # Enables Quick Output Discharge feature")
        End If
        Return New ScriptVariable(CreateVarName(), DataType.Bool, True)
    End Function

    Private Function c_vpp_set_0v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_0V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 0V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_5v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_5V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 5V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_5v25(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_5V25)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 5.25V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_5v5(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_5V5)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 5.5V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_9v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_9V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 9V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_10v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_10V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 10V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_10v5(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_10V5)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 10.5V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_11v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_11V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 11V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_11v5(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_11V5)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 11.5V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_12v(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_12V)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 12V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_12v5(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_12V5)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 12.5V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_set_12v75(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        If (Not MyDevice.HW_VERSION = 2.4F) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "This command is not compatible with hardware version"}
        End If
        Dim result = EXPIO_VPP_SET(MyDevice, FCUSB_VPP_SET.VPP_12V75)
        If result Then FCUSB_IF.PrintConsole("VPP pin set to: 12.75V")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_relay(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result As Boolean
        If CBool(arguments(0).Value) Then
            EXPIO_VPP_CTRL(MyDevice, FCUSB_VPP_CTRL.VPP_RELAY_ON)
            FCUSB_IF.PrintConsole("VPP Relay enabled")
        Else
            EXPIO_VPP_CTRL(MyDevice, FCUSB_VPP_CTRL.VPP_RELAY_OFF)
            FCUSB_IF.PrintConsole("VPP Relay disabled")
        End If
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_enable(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_CTRL(MyDevice, FCUSB_VPP_CTRL.VPP_ENABLE)
        If result Then FCUSB_IF.PrintConsole("VPP charge pump enabled")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_disable(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_CTRL(MyDevice, FCUSB_VPP_CTRL.VPP_DISABLE)
        If result Then FCUSB_IF.PrintConsole("VPP charge pump disabled")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function c_vpp_discharge(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If (Not MyDevice.HWBOARD = FCUSB_BOARD.XPORT_PCB2) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "VPP commands are only compatible with XPORT"}
        End If
        Dim result = EXPIO_VPP_CTRL(MyDevice, FCUSB_VPP_CTRL.VPP_DISCHARGE)
        If result Then FCUSB_IF.PrintConsole("VPP output discharged")
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

    Private Function EXPIO_VPP_CTRL(FCUSB_USB As FCUSB_DEVICE, vpp_opt As FCUSB_VPP_CTRL) As Boolean
        Dim pin_index As UInt32 = FCUSB_HW_IOCTRL.VPP_CTRL
        Dim io_cfg As UInt32 = FCUSB_HW_IOCONFIG.None
        Dim opt As UInt32 = vpp_opt
        Dim usb_cmd As UInt32 = (CUInt(opt) << 12) Or (CUInt(io_cfg) << 8) Or pin_index
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CTRL, Nothing, usb_cmd)
        Utilities.Sleep(10)
        Return result
    End Function

    Private Function EXPIO_VPP_SET(FCUSB_USB As FCUSB_DEVICE, vpp_level As FCUSB_VPP_SET) As Boolean
        Dim pin_index As UInt32 = FCUSB_HW_IOCTRL.VPP_SET
        Dim io_cfg As UInt32 = FCUSB_HW_IOCONFIG.None
        Dim opt As UInt32 = vpp_level
        Dim usb_cmd As UInt32 = (CUInt(opt) << 12) Or (CUInt(io_cfg) << 8) Or pin_index
        Dim result = FCUSB_USB.USB_CONTROL_MSG_OUT(USBREQ.EXPIO_CTRL, Nothing, usb_cmd)
        Utilities.Sleep(10)
        Return result
    End Function

#End Region

#Region "FLASH commands"

    Friend Function c_norflash_parallel_add(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim flash_name As String = CStr(arguments(0).Value)
        Dim ID_MFG As Byte = CByte(CUInt(arguments(1).Value))
        Dim ID_PART As UInt16 = CUShort(CUInt(arguments(2).Value) And &HFFFFUI)
        Dim flash_size As UInt32 = CUInt(arguments(3).Value)
        Dim flash_if As VCC_IF = CType(CInt(arguments(4).Value), VCC_IF)
        Dim block_layout As BLKLYT = CType(CInt(arguments(5).Value), BLKLYT)
        Dim prog_mode As MFP_PRG = CType(CInt(arguments(6).Value), MFP_PRG)
        Dim delay_mode As MFP_DELAY = CType(CInt(arguments(7).Value), MFP_DELAY)
        Dim new_mem_part As New P_NOR(flash_name, ID_MFG, CUShort(ID_PART And &HFFFFUI), flash_size, flash_if, block_layout, prog_mode, delay_mode)
        'Delete existing entry
        Dim part_result As New FlashDetectResult
        part_result.MFG = ID_MFG
        part_result.ID1 = ID_PART
        Dim exist_device() As Device = FCUSB_IF.MyDatabase.FindDevices(part_result, MemoryType.PARALLEL_NOR)
        If exist_device IsNot Nothing Then
            For Each item In exist_device
                FCUSB_IF.MyDatabase.FlashDB.Remove(item)
            Next
        End If
        FCUSB_IF.MyDatabase.FlashDB.Add(new_mem_part)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.Integer)
        sv.Value = FCUSB_IF.MyDatabase.FlashDB.Count - 1
        Return sv
    End Function

    Friend Function c_norflash_sector_add(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim device_index As Int32 = CInt(arguments(0).Value)
        Dim size As Int32 = CInt(arguments(1).Value)
        Dim d As Device = FCUSB_IF.MyDatabase.FlashDB(device_index)
        If d.GetType() Is GetType(P_NOR) Then
            Dim nor_flash As P_NOR = DirectCast(d, P_NOR)
            nor_flash.AddSector(size)
        End If
        Return Nothing
    End Function


#End Region

#Region "Parallel"

    Friend Function c_parallel_test(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not FCUSB_IF.Mode = DeviceMode.PNOR Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in parallel operation mode"}
        End If
        Dim PNOR_IF As New PARALLEL_NOR(FCUSB_IF, MyDevice)
        Dim td As New Thread(AddressOf PNOR_IF.PARALLEL_PORT_TEST)
        td.Start()
        Return Nothing
    End Function

    Friend Function c_parallel_command(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not FCUSB_IF.Mode = DeviceMode.PNOR Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in parallel operation mode"}
        End If
        Dim PNOR_IF As New PARALLEL_NOR(FCUSB_IF, MyDevice)
        Dim cmd_addr As UInt32 = CUInt(arguments(0).Value)
        Dim cmd_data As UInt16 = CUShort(CUInt(arguments(1).Value) And &HFFFF)
        PNOR_IF.WriteCommandData(cmd_addr, cmd_data)
        Return Nothing
    End Function

    Friend Function c_parallel_write(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not FCUSB_IF.Mode = DeviceMode.PNOR Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in parallel operation mode"}
        End If
        Dim PNOR_IF As New PARALLEL_NOR(FCUSB_IF, MyDevice)
        Dim cmd_addr As UInt32 = CUInt(arguments(0).Value)
        Dim cmd_data As UInt16 = CUShort(CUInt(arguments(1).Value) And &HFFFF)
        PNOR_IF.WriteMemoryAddress(cmd_addr, cmd_data)
        Return Nothing
    End Function

    Friend Function c_parallel_read(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not (FCUSB_IF.Mode = DeviceMode.PNOR Or FCUSB_IF.Mode = DeviceMode.P_EEPROM) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in parallel operation mode"}
        End If
        Dim PNOR_IF As New PARALLEL_NOR(FCUSB_IF, MyDevice)
        Dim cmd_addr As UInt32 = CUInt(arguments(0).Value)
        Dim sv As New ScriptVariable(CreateVarName(), DataType.UInteger)
        sv.Value = PNOR_IF.ReadMemoryAddress(cmd_addr)
        Return sv
    End Function

    Friend Function c_parallel_io(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not (FCUSB_IF.Mode = DeviceMode.PNOR Or FCUSB_IF.Mode = DeviceMode.P_EEPROM) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in parallel operation mode"}
        End If
        Dim pin_name As String = CStr(arguments(0).Value)
        Dim pin_cfg As String = CStr(arguments(1).Value).ToUpper()
        Dim user_io_opt As Integer = 0
        If arguments.Length = 3 Then user_io_opt = CInt(arguments(2).Value)
        Dim PNOR_IF As New PARALLEL_NOR(FCUSB_IF, MyDevice)
        Dim cmd As FCUSB_HW_IOCTRL = Nothing
        Dim oper As FCUSB_HW_IOCONFIG
        Dim hw_opt As FCUSB_HW_OPT = FCUSB_HW_OPT.DONT_CHANGE
        Try
            cmd = GetIOCTRLFromName(pin_name)
        Catch ex As Exception
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Pin name is not valid"}
        End Try
        Select Case pin_cfg
            Case "LOW"
                oper = FCUSB_HW_IOCONFIG.OUTPUT_LOW
            Case "HIGH"
                oper = FCUSB_HW_IOCONFIG.OUTPUT_HIGH
            Case "INPUT"
                oper = FCUSB_HW_IOCONFIG.INPUT
            Case "INPUT_PU"
                oper = FCUSB_HW_IOCONFIG.INPUT_PULLUP
            Case Else
                Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Pin config is not valid"}
        End Select
        If user_io_opt = 0 Then
            hw_opt = FCUSB_HW_OPT.DONT_CHANGE
        ElseIf user_io_opt = 1 Then
            hw_opt = FCUSB_HW_OPT.CLEAR_FIRST '1
        ElseIf user_io_opt = 2 Then
            hw_opt = FCUSB_HW_OPT.FILL_FIRST '2
        End If
        Dim result = PNOR_IF.EXPIO_HWCONTROL(cmd, oper, hw_opt)
        Return New ScriptVariable(CreateVarName(), DataType.Bool, result)
    End Function

#End Region

#Region "EMMC"

    Friend Function c_emmc_extcsd_write(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim MyDevice = Me.FCUSB_IF.GetDevice(Me.FCUSB_SelectedIndex)
        If MyDevice Is Nothing OrElse (Not MyDevice.IS_CONNECTED) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "FlashcatUSB device is not connected"}
        End If
        If Not (FCUSB_IF.Mode = DeviceMode.EMMC) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "Device is not in EMMC operation mode"}
        End If
        Dim EMMC_IF As New EMMC_Programmer(FCUSB_IF, MyDevice)
        Dim cmd_offset As Integer = CInt(arguments(0).Value)
        Dim cmd_value As Integer = CInt(arguments(1).Value)
        If (cmd_offset < 0 OrElse cmd_offset > 255) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "EMMC extcsd_write register offset should be between 0 and 255"}
        End If

        If (cmd_value < 0 OrElse cmd_value > 255) Then
            Return New ScriptVariable("ERROR", DataType.Error) With {.Value = "EMMC extcsd_write register value should be between 0 and 255"}
        End If
        EMMC_IF.EMMC_Write_ExtCSD(cmd_offset, CByte(cmd_value And 255))
        Return Nothing
    End Function

#End Region


    Private Delegate Sub UpdateFunction_Progress(index As Integer, percent As Integer)
    Private Delegate Sub UpdateFunction_Status(index As Integer, msg As String)

    Private Sub Callback_UpdatePercent(index As Integer, percent As Integer)
        SetProgress(percent)
    End Sub

    Private Sub Callback_UpdateStatus(index As Integer, task As String)
        FCUSB_IF.SetStatus(task)
    End Sub

    Private Function c_endian(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim endian_mode As String = arguments(0).Value.ToString.ToUpper
        Select Case endian_mode
            Case "MSB"
                FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.BigEndian32
            Case "LSB"
                FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.LittleEndian32_16bit
            Case "LSB16"
                FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.LittleEndian32_16bit
            Case "LSB8"
                FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.LittleEndian32_8bit
            Case Else
                FCUSB_IF.MySettings.BIT_ENDIAN = Utilities.BitEndianMode.BigEndian32
        End Select
        Return Nothing
    End Function

    Private Function c_verify(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim verify_bool As Boolean = CBool(arguments(0).Value)
        FCUSB_IF.MySettings.VERIFY_WRITE = verify_bool
        Return Nothing
    End Function

    Private Function c_mode(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Return New ScriptVariable(CreateVarName(), DataType.String, FlashcatSettings.DeviceModetoString(FCUSB_IF.Mode))
    End Function

    Private Function c_refresh(arguments() As ScriptVariable, Index As Int32) As ScriptVariable
        Dim count As Integer = FCUSB_IF.MEM_IF.DeviceCount
        For i = 0 To count - 1
            Dim mem_device As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(i)
            mem_device.Controls_Refresh()
        Next
        Return Nothing
    End Function

    'Reads the data from flash and verifies it (returns nothing on error)
    Private Function ReadMemoryVerify(address As UInt32, data_len As UInt32, index As Integer) As Byte()
        Dim cb As New MemoryDeviceInstance.StatusCallback
        cb.UpdatePercent = New UpdateFunction_Progress(AddressOf Callback_UpdatePercent)
        cb.UpdateTask = New UpdateFunction_Status(AddressOf Callback_UpdateStatus)
        Dim memDev As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(index)
        Dim FlashData1() As Byte = memDev.ReadBytes(address, data_len, cb)
        If FlashData1 Is Nothing Then Return Nothing
        Dim FlashData2() As Byte = memDev.ReadBytes(address, data_len, cb)
        If FlashData2 Is Nothing Then Return Nothing
        If Not FlashData1.Length = FlashData2.Length Then Return Nothing 'Error already?
        If FlashData1.Length = 0 Then Return Nothing
        If FlashData2.Length = 0 Then Return Nothing
        Dim DataWords1() As UInt32 = Utilities.Bytes.ToUIntArray(FlashData1) 'This is the one corrected
        Dim DataWords2() As UInt32 = Utilities.Bytes.ToUIntArray(FlashData2)
        Dim Counter As Integer
        Dim CheckAddr, CheckValue, CheckArray() As UInt32
        Dim Data() As Byte
        Dim ErrCount As Integer = 0
        For Counter = 0 To DataWords1.Length - 1
            If Not DataWords1(Counter) = DataWords2(Counter) Then
                If ErrCount = 100 Then Return Nothing 'Too many errors
                ErrCount = ErrCount + 1
                CheckAddr = CUInt(address + (Counter * 4)) 'Address to verify
                Data = memDev.ReadBytes(CheckAddr, 4)
                CheckArray = Utilities.Bytes.ToUIntArray(Data) 'Will only read one element
                CheckValue = CheckArray(0)
                If DataWords1(Counter) = CheckValue Then 'Our original data matched
                ElseIf DataWords2(Counter) = CheckValue Then 'Our original was incorrect
                    DataWords1(Counter) = DataWords2(Counter)
                Else
                    Return Nothing '3 reads of the same data did not match, return error!
                End If
            End If
        Next
        Dim DataOut() As Byte = Utilities.Bytes.FromUint32Array(DataWords1)
        ReDim Preserve DataOut(FlashData1.Length - 1)
        Return DataOut 'Checked ok!
    End Function

    'Reads the data from flash and verifies it (returns nothing on error)
    Private Function ReadVerify(address As Long, data_len As Long, index As Integer) As Byte()
        Dim cb As New MemoryDeviceInstance.StatusCallback
        cb.UpdatePercent = New UpdateFunction_Progress(AddressOf Callback_UpdatePercent)
        cb.UpdateTask = New UpdateFunction_Status(AddressOf Callback_UpdateStatus)
        Dim memDev As MemoryDeviceInstance = FCUSB_IF.MEM_IF.GetDevice(index)
        Return memDev.ReadBytes(address, data_len, cb)
    End Function

    Private Function CreateVarName() As String
        Return MyProcessor.CurrentVars.GetNewName()
    End Function

    Private Sub PrintConsole(msg As String)
        FCUSB_IF.PrintConsole(msg)
    End Sub

    Private Sub SetProgress(percent As Integer)
        Me.FCUSB_IF.SetProgress(percent)
    End Sub



End Class
