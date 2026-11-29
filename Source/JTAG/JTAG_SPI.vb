Imports FlashcatUSB.FlashMemory
Imports FlashcatUSB.JTAG

Public Class JTAG_SPI
    Public SPI_Part As SPI_NOR 'Contains the SPI Flash definition
    Private SPI_JTAG_PROTOCOL As JTAG_SPI_Type
    Private SPI_MIPS_JTAG_IF As MIPS_SPI_API
    Private MyJTAG As JTAG_IF

    Private Const MAX_USB_BUFFER_SIZE As UShort = 2048

    Sub New(j_if As JTAG_IF)
        Me.MyJTAG = j_if
    End Sub

    'Returns TRUE if the JTAG can detect a connected flash to the SPI port
    Public Function SPI_Detect(spi_if As JTAG_SPI_Type) As Boolean
        SPI_JTAG_PROTOCOL = spi_if
        If spi_if = JTAG_SPI_Type.ATH_MIPS Or spi_if = JTAG_SPI_Type.BCM_MIPS Then
            SPI_MIPS_JTAG_IF = New MIPS_SPI_API(SPI_JTAG_PROTOCOL)
            Dim reg As UInt32 = SPI_SendCommand(SPI_MIPS_JTAG_IF.READ_ID, 1, 3)
            Me.MyJTAG.FCUSB_IF.PrintConsole(String.Format("JTAG: SPI register returned {0}", "0x" & Hex(reg)))
            If reg = 0 OrElse reg = &HFFFFFFFFUI Then
                Return False
            Else
                Dim MFG_BYTE As Byte = CByte((reg And &HFF0000) >> 16)
                Dim PART_ID As UInt16 = CUShort(reg And &HFFFF)
                SPI_Part = CType(Me.MyJTAG.FCUSB_IF.MyDatabase.FindDevice(MFG_BYTE, PART_ID, 0, MemoryType.SERIAL_NOR), SPI_NOR)
                If SPI_Part IsNot Nothing Then
                    Me.MyJTAG.FCUSB_IF.PrintConsole(String.Format("JTAG: SPI flash detected ({0})", SPI_Part.NAME))
                    If SPI_JTAG_PROTOCOL = JTAG_SPI_Type.BCM_MIPS Then
                        Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, 0, DATA_WIDTH.Word)
                        Dim data() As Byte = SPI_ReadFlash(0, 4)
                    End If
                    Return True
                Else
                    Me.MyJTAG.FCUSB_IF.PrintConsole("JTAG: SPI flash not found in database")
                End If
            End If
        ElseIf spi_if = JTAG_SPI_Type.BCM_ARM Then
            If Not Me.MyJTAG.FCUSB_USB.HWBOARD = USB.FCUSB_BOARD.Professional_PCB5 Then
                Me.MyJTAG.FCUSB_IF.PrintConsole("JTAG: Error, ARM extension is only supported on FlashcatUSB Professional")
                Return False
            End If
            'This is a test
            'WriteMemory(&H1B000400, &H5A010203, DATA_WIDTH.Word)
            'Dim result As UInt32 = ReadMemory(&H1B000400, DATA_WIDTH.Word)

            'Dim QSPI_MSPI_BASE As UInt32 = &H18027000
            'Dim QSPI_mspi_SPCR1_LSB As UInt32 = QSPI_MSPI_BASE + &H208
            'Dim QSPI_mspi_SPCR1_MSB As UInt32 = QSPI_MSPI_BASE + &H20C
            'Dim QSPI_mspi_NEWQP As UInt32 = QSPI_MSPI_BASE + &H210
            'Dim QSPI_mspi_ENDQP As UInt32 = QSPI_MSPI_BASE + &H214
            'Dim QSPI_mspi_SPCR2 As UInt32 = QSPI_MSPI_BASE + &H218
            'Dim QSPI_mspi_SPCR0_LSB As UInt32 = QSPI_MSPI_BASE + &H200
            'Dim QSPI_mspi_SPCR0_MSB As UInt32 = QSPI_MSPI_BASE + &H204
            'Dim QSPI_bspi_registers_MAST_N_BOOT_CTRL As UInt32 = QSPI_MSPI_BASE + &H8

            'Dim cru_addr As UInt32 = &H1803E000
            'Dim cru_reg As UInt32 = ReadMemory(cru_addr, DATA_WIDTH.Word)
            'WriteMemory(cru_addr, cru_reg And (Not cru_reg), DATA_WIDTH.Word) 'BSPI clock configuration

            'WriteMemory(QSPI_mspi_SPCR1_LSB, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_SPCR1_MSB, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_NEWQP, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_ENDQP, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_SPCR2, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_SPCR0_LSB, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_mspi_SPCR0_MSB, 0, DATA_WIDTH.Word)
            'WriteMemory(QSPI_bspi_registers_MAST_N_BOOT_CTRL, 0, DATA_WIDTH.Word)

            'Dim uboot() As Byte = Utilities.GetResourceAsBytes("arm_spi.bin")
            'Dim UBOOT_ADDR As UInt32 = &H1B000400 'Where in RAM the ARM exec is stored
            'Dim SPI_ADDR As UInt32 = &H1B001000 'Where in RAM SPI data is stored
            'WriteMemory(UBOOT_ADDR, uboot) 'This stores our ARM code

        End If
        Return False
    End Function

    'Includes chip-specific API for connecting JTAG->SPI
    Private Class MIPS_SPI_API
        Public Property BASE As UInt32
        'Register addrs
        Public Property REG_CNTR As UInt32
        Public Property REG_DATA As UInt32
        Public Property REG_OPCODE As UInt32
        'Control CODES
        Public Property CTL_Start As UInt32
        Public Property CTL_Busy As UInt32
        'OP CODES
        Public Property READ_ID As UShort '16 bits
        Public Property WREN As UShort
        Public Property SECTORERASE As UShort
        Public Property RD_STATUS As UShort
        Public Property PAGEPRG As UShort

        Sub New(spi_type As JTAG_SPI_Type)
            Me.BASE = &H1FC00000UI
            Select Case spi_type
                Case JTAG_SPI_Type.BCM_MIPS
                    REG_CNTR = &H18000040
                    REG_OPCODE = &H18000044
                    REG_DATA = &H18000048
                    CTL_Start = &H80000000UI
                    CTL_Busy = &H80000000UI
                    READ_ID = &H49F
                    WREN = &H6
                    SECTORERASE = &H2D8
                    RD_STATUS = &H105
                    PAGEPRG = &H402
                Case JTAG_SPI_Type.BCM_ARM
                    REG_CNTR = &H11300000
                    REG_OPCODE = &H11300004
                    REG_DATA = &H11300008
                    CTL_Start = &H11300100
                    CTL_Busy = &H11310000
                    READ_ID = &H9F
                    WREN = &H6
                    SECTORERASE = &HD8
                    RD_STATUS = &H5
                    PAGEPRG = &H2
            End Select
        End Sub

    End Class

    Public Function SPI_EraseBulk() As Boolean
        Try
            Me.MyJTAG.FCUSB_IF.PrintConsole("Erasing entire SPI flash (this could take a moment)")
            Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, 0, DATA_WIDTH.Word) 'Might need to be for Ath too
            SPI_SendCommand(SPI_MIPS_JTAG_IF.WREN, 1, 0)
            Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_OPCODE, SPI_MIPS_JTAG_IF.BASE, DATA_WIDTH.Word)
            Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, &H800000C7UI, DATA_WIDTH.Word) 'Might need to be for Ath too
            SPI_WaitUntilReady()
            Me.MyJTAG.FCUSB_IF.PrintConsole("Erase operation complete!")
            Return True
        Catch ex As Exception
        End Try
        Return False
    End Function

    Public Function SPI_SectorErase(secotr_ind As Integer) As Boolean
        Try
            Dim Addr24 As UInteger = SPI_FindSectorBase(secotr_ind)
            Dim reg As UInt32 = SPI_GetControlReg()
            If SPI_JTAG_PROTOCOL = JTAG_SPI_Type.BCM_MIPS Then
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, 0, DATA_WIDTH.Word)
                SPI_SendCommand(SPI_MIPS_JTAG_IF.WREN, 1, 0)
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_OPCODE, Addr24 Or SPI_MIPS_JTAG_IF.SECTORERASE, DATA_WIDTH.Word)
                reg = (reg And &HFFFFFF00UI) Or SPI_MIPS_JTAG_IF.SECTORERASE Or SPI_MIPS_JTAG_IF.CTL_Start
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, reg, DATA_WIDTH.Word)
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, 0, DATA_WIDTH.Word)
            ElseIf SPI_JTAG_PROTOCOL = JTAG_SPI_Type.ATH_MIPS Then
                SPI_SendCommand(SPI_MIPS_JTAG_IF.WREN, 1, 0)
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_OPCODE, (Addr24 << 8) Or SPI_MIPS_JTAG_IF.SECTORERASE, DATA_WIDTH.Word)
                reg = (reg And &HFFFFFF00UI) Or &H4UI Or SPI_MIPS_JTAG_IF.CTL_Start
                Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, reg, DATA_WIDTH.Word)
            End If
            SPI_WaitUntilReady()
            SPI_GetControlReg()
        Catch ex As Exception
        End Try
        Return True
    End Function

    Public Function SPI_WriteData(Address As UInt32, data() As Byte) As Boolean
        Try
            Do Until data.Length Mod 4 = 0
                ReDim Preserve data(data.Length)
                data(data.Length - 1) = 255
            Loop
            Dim TotalBytes As Integer = data.Length
            Dim WordBytes As Integer = CInt(Math.Floor(TotalBytes / 4) * 4)
            Dim DataToWrite(WordBytes - 1) As Byte 'Word aligned
            Array.Copy(data, DataToWrite, WordBytes)
            Dim BytesRemaining As Integer = DataToWrite.Length
            Dim BytesWritten As Integer = 0
            Dim BlockToWrite() As Byte
            While BytesRemaining > 0
                If BytesRemaining > MAX_USB_BUFFER_SIZE Then
                    ReDim BlockToWrite(MAX_USB_BUFFER_SIZE - 1)
                Else
                    ReDim BlockToWrite(BytesRemaining - 1)
                End If
                Array.Copy(DataToWrite, BytesWritten, BlockToWrite, 0, BlockToWrite.Length)
                SPI_WriteFlash(Address, BlockToWrite)
                BytesWritten += BlockToWrite.Length
                BytesRemaining -= BlockToWrite.Length
                Address += CUInt(BlockToWrite.Length)
            End While
            Return True
        Catch ex As Exception
            Return False
        End Try
    End Function

    Public Function SPI_SendCommand(SPI_OPCODE As UInt16, BytesToWrite As UInt32, BytesToRead As UInt32) As UInt32
        Me.MyJTAG.WriteMemory(&HBF000000UI, 0, DATA_WIDTH.Word)
        If SPI_JTAG_PROTOCOL = JTAG_SPI_Type.BCM_MIPS Then
            Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, 0, DATA_WIDTH.Word)
        End If
        Dim reg As UInt32 = SPI_GetControlReg() 'Zero
        Select Case SPI_JTAG_PROTOCOL
            Case JTAG_SPI_Type.BCM_MIPS
                reg = (reg And &HFFFFFF00UI) Or SPI_OPCODE Or SPI_MIPS_JTAG_IF.CTL_Start
            Case JTAG_SPI_Type.ATH_MIPS
                reg = (reg And &HFFFFFF00UI) Or BytesToWrite Or (BytesToRead << 4) Or SPI_MIPS_JTAG_IF.CTL_Start
        End Select
        Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_OPCODE, SPI_OPCODE, DATA_WIDTH.Word)
        Me.MyJTAG.WriteMemory(SPI_MIPS_JTAG_IF.REG_CNTR, reg, DATA_WIDTH.Word)
        reg = SPI_GetControlReg()
        If (BytesToRead > 0) Then
            reg = Me.MyJTAG.ReadMemory(SPI_MIPS_JTAG_IF.REG_DATA, DATA_WIDTH.Word)
            Select Case BytesToRead
                Case 1
                    reg = (reg And 255UI)
                Case 2
                    reg = ((reg And 255UI) << 8) Or ((reg And &HFF00UI) >> 8)
                Case 3
                    reg = ((reg And 255UI) << 16) Or (reg And &HFF00UI) Or ((reg And &HFF0000UI) >> 16)
                Case 4
                    reg = ((reg And 255UI) << 24) Or ((reg And &HFF00UI) << 8) Or ((reg And &HFF0000UI) >> 8) Or ((reg And &HFF000000UI) >> 24)
            End Select
            Return reg
        End If
        Return 0
    End Function
    'Returns the total number of sectors
    Public Function SPI_SectorCount() As Integer
        Dim secSize As Long = &H10000L '64KB
        Return CInt(SPI_Part.FLASH_SIZE \ secSize)
    End Function

    Public Function SPI_SectorWrite(sector_index As Integer, data() As Byte) As Boolean
        Dim Addr As UInteger = SPI_FindSectorBase(sector_index)
        SPI_WriteData(Addr, data)
        Return True
    End Function

    Public Function SPI_FindSectorBase(sectorInt As Integer) As UInteger
        Return CUInt(SPI_GetSectorSize(0) * sectorInt)
    End Function

    Public Function SPI_GetSectorSize(sector_ind As Integer) As Integer
        Return &H10000
    End Function

    Public Function SPI_GetControlReg() As UInt32
        Dim i As Integer = 0
        Dim reg As UInt32
        Do
            If Not i = 0 Then Threading.Thread.Sleep(25)
            reg = Me.MyJTAG.ReadMemory(SPI_MIPS_JTAG_IF.REG_CNTR, DATA_WIDTH.Word)
            i = i + 1
            If i = 20 Then Return 0
        Loop While ((reg And SPI_MIPS_JTAG_IF.CTL_Busy) > 0)
        Return reg
    End Function

    Public Sub SPI_WaitUntilReady()
        Dim reg As UInt32
        Do
            reg = SPI_SendCommand(SPI_MIPS_JTAG_IF.RD_STATUS, 1, 4)
        Loop While ((reg And 1) > 0)
    End Sub

    Public Function SPI_ReadFlash(addr32 As UInt32, count As Integer) As Byte()
        Return Me.MyJTAG.ReadMemory(SPI_MIPS_JTAG_IF.BASE + addr32, count)
    End Function

    Private Function SPI_WriteFlash(addr32 As UInt32, data_out() As Byte) As Boolean
        Dim OpCode As Byte
        Select Case SPI_JTAG_PROTOCOL
            Case JTAG_SPI_Type.BCM_MIPS
                OpCode = USB.USBREQ.JTAG_FLASHSPI_BRCM
            Case JTAG_SPI_Type.ATH_MIPS
                OpCode = USB.USBREQ.JTAG_FLASHSPI_ATH
        End Select
        Dim setup_data(7) As Byte
        Dim data_len As Integer = data_out.Length
        setup_data(0) = CByte(addr32 And 255)
        setup_data(1) = CByte((addr32 >> 8) And 255)
        setup_data(2) = CByte((addr32 >> 16) And 255)
        setup_data(3) = CByte((addr32 >> 24) And 255)
        setup_data(4) = CByte(data_len And 255)
        setup_data(5) = CByte((data_len >> 8) And 255)
        setup_data(6) = CByte((data_len >> 16) And 255)
        setup_data(7) = CByte((data_len >> 24) And 255)
        If Not Me.MyJTAG.FCUSB_USB.USB_CONTROL_MSG_OUT(CType(OpCode, USB.USBREQ), setup_data) Then Return Nothing 'Sends setup command and data
        Return Me.MyJTAG.FCUSB_USB.USB_BULK_OUT(data_out)
    End Function

    Public Enum JTAG_SPI_Type As Integer
        BCM_MIPS = 1
        ATH_MIPS = 2
        BCM_ARM = 3
    End Enum


End Class
