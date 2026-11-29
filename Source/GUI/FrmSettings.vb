Imports System.ComponentModel
Imports System.Resources
Imports FlashcatUSB.ECC_LIB
Imports FlashcatUSB.FlashMemory

Public Class FrmSettings
    Private RM As ResourceManager = FCUSB_IF.MyResourceManager

    Private otp_devices As New List(Of OTP_EPROM)
    Private one_mhz As UInt32 = 1000000

    Public Property ECC_FEATURE_ENABLED As Boolean = False

    Sub New()
        ' This call is required by the designer.
        InitializeComponent()

        ' Add any initialization after the InitializeComponent() call.
    End Sub

    Private Sub FrmSettings_Load(sender As Object, e As EventArgs) Handles Me.Load
        cmdEccRemove.Enabled = False
        cmdEccSelect.Enabled = False
        lblChunkSize.Visible = False
        Language_setup()
        Microwire_Init()
        Me.MyTabs.DrawMode = TabDrawMode.OwnerDrawFixed
        cbDisableSE.Checked = FCUSB_IF.MySettings.DISABLE_SE
        rbX8UseByteMode.Checked = True
        If FCUSB_IF.MySettings.NOR_X8_MODE = 0 Then
            rbX8UseByteMode.Enabled = False
            rbX8_UseDQ0_7_Only.Enabled = False
            cbNORX8Mode.Checked = False
        ElseIf FCUSB_IF.MySettings.NOR_X8_MODE = 1 Then
            rbX8UseByteMode.Enabled = True
            rbX8_UseDQ0_7_Only.Enabled = True
            cbNORX8Mode.Checked = True
            rbX8UseByteMode.Checked = True
        ElseIf FCUSB_IF.MySettings.NOR_X8_MODE = 2 Then
            rbX8UseByteMode.Enabled = True
            rbX8_UseDQ0_7_Only.Enabled = True
            cbNORX8Mode.Checked = True
            rbX8_UseDQ0_7_Only.Checked = True
        End If
        If (FCUSB_IF.MySettings.MULTI_CE = 0) Then
            cb_ce_select.SelectedIndex = 0
        ElseIf (FCUSB_IF.MySettings.MULTI_CE < 18) Then
            cb_ce_select.SelectedIndex = 0
        Else
            Try
                cb_ce_select.SelectedIndex = (FCUSB_IF.MySettings.MULTI_CE - 17)
            Catch ex As Exception
                cb_ce_select.SelectedIndex = 0
            End Try
        End If
        cbNandCE.SelectedIndex = FCUSB_IF.MySettings.NAND_CE_SELECT
        SPI_SetMaximumClockSettings()
        If FCUSB_IF.MySettings.SPI_FASTREAD Then
            rb_fastread_op.Checked = True
        Else
            rb_read_op.Checked = True
        End If
        Dim all_bytes(254) As String
        For i = 1 To 255
            all_bytes(i - 1) = "0x" & Hex(i).PadLeft(2, "0"c)
        Next
        op_read.Items.AddRange(all_bytes)
        op_fastread.Items.AddRange(all_bytes)
        op_prog.Items.AddRange(all_bytes)
        op_sectorerase.Items.AddRange(all_bytes)
        op_we.Items.AddRange(all_bytes)
        op_ce.Items.AddRange(all_bytes)
        op_rs.Items.AddRange(all_bytes)
        op_ws.Items.AddRange(all_bytes)
        op_ewsr.Items.AddRange(all_bytes)
        CustomDevice_LoadSettings()
        cb_preserve.Checked = FCUSB_IF.MySettings.NAND_Preserve
        cb_mismatch.Checked = FCUSB_IF.MySettings.NAND_SkipBadBlock
        If FCUSB_IF.MySettings.NAND_BadBlockMode = BadBlockMarker.Disabled Then
            cb_badblock_disabled.Checked = True
        Else
            cb_badblock_enabled.Checked = True
            Dim markers As Integer = FCUSB_IF.MySettings.NAND_BadBlockMode
            If (markers And BadBlockMarker._1stByte_FirstPage) > 0 Then
                cb_badmarker_1st_page1.Checked = True
            End If
            If (markers And BadBlockMarker._1stByte_SecondPage) > 0 Then
                cb_badmarker_1st_page2.Checked = True
            End If
            If (markers And BadBlockMarker._1stByte_LastPage) > 0 Then
                cb_badmarker_1st_lastpage.Checked = True
            End If
            If (markers And BadBlockMarker._6thByte_FirstPage) > 0 Then
                cb_badmarker_6th_page1.Checked = True
            End If
            If (markers And BadBlockMarker._6thByte_SecondPage) > 0 Then
                cb_badmarker_6th_page2.Checked = True
            End If
        End If
        Select Case FCUSB_IF.MySettings.NAND_Layout
            Case NandMemLayout.Separated
                rb_mainspare_default.Checked = True
            Case NandMemLayout.Segmented_4
                rb_mainspare_segmented_4.Checked = True
            Case NandMemLayout.Segmented_8
                rb_mainspare_segmented_8.Checked = True
        End Select
        Try
            cbNAND_Speed.SelectedIndex = FCUSB_IF.MySettings.NAND_Speed
        Catch ex As Exception
            cbNAND_Speed.SelectedIndex = 0
        End Try
        If FCUSB_IF.MySettings.NAND_UseRBx Then
            rbNandWait_RBx.Checked = True
        Else
            rbNandWait_SR.Checked = True
        End If
        SetupSerialEEPROM()
        SetupParallelEEPROM()
        ParallelRawDevice_Load()
        Setup_I2C_SWI_tab()
        cb_spinand_disable_ecc.Checked = FCUSB_IF.MySettings.SPI_NAND_DISABLE_ECC
        cb_nand_image_readverify.Checked = FCUSB_IF.MySettings.NAND_Verify
        ECC_Feature_Load()
        Try
            cb_retry_write.SelectedIndex = FCUSB_IF.MySettings.RETRY_WRITE_ATTEMPTS
        Catch ex As Exception
            cb_retry_write.SelectedIndex = 0
        End Try
        cbSrec.SelectedIndex = FCUSB_IF.MySettings.SREC_DATAMODE
        Select Case FCUSB_IF.MySettings.JTAG_SPEED
            Case JTAG.JTAG_SPEED._10MHZ
                cb_jtag_tck_speed.SelectedIndex = 0
            Case JTAG.JTAG_SPEED._20MHZ
                cb_jtag_tck_speed.SelectedIndex = 1
            Case JTAG.JTAG_SPEED._40MHZ
                cb_jtag_tck_speed.SelectedIndex = 2
        End Select
        For Each item In cb_nor_read_access.Items
            If item.ToString.StartsWith(CStr(FCUSB_IF.MySettings.NOR_READ_ACCESS)) Then
                cb_nor_read_access.SelectedItem = item
                Exit For
            End If
        Next
        For Each item In cb_nor_we_pulse.Items
            If item.ToString.StartsWith(CStr(FCUSB_IF.MySettings.NOR_WE_PULSE)) Then
                cb_nor_we_pulse.SelectedItem = item
                Exit For
            End If
        Next
        If Me.ECC_FEATURE_ENABLED Then
            gb_nandecc_title.Enabled = True
        Else
            gb_nandecc_title.Enabled = False
            MyTabs.TabPages.Remove(TabECC)
        End If
    End Sub

    Private Sub SPI_SetMaximumClockSettings()
        Select Case FCUSB_IF.MySettings.SPI_CLOCK_MAX
            Case SPI.SPI_SPEED.MHZ_32
                cb_spi_clock.SelectedIndex = 0
            Case SPI.SPI_SPEED.MHZ_24
                cb_spi_clock.SelectedIndex = 1
            Case SPI.SPI_SPEED.MHZ_16
                cb_spi_clock.SelectedIndex = 2
            Case SPI.SPI_SPEED.MHZ_12
                cb_spi_clock.SelectedIndex = 3
            Case SPI.SPI_SPEED.MHZ_8
                cb_spi_clock.SelectedIndex = 4
            Case SPI.SPI_SPEED.MHZ_4
                cb_spi_clock.SelectedIndex = 5
            Case SPI.SPI_SPEED.MHZ_2
                cb_spi_clock.SelectedIndex = 6
            Case SPI.SPI_SPEED.MHZ_1
                cb_spi_clock.SelectedIndex = 7
            Case Else
                cb_spi_clock.SelectedIndex = 4 'SPI_SPEED.MHZ_8
        End Select
        Select Case FCUSB_IF.MySettings.SQI_CLOCK_MAX
            Case SPI.SQI_SPEED.MHZ_40
                cb_sqi_clock.SelectedIndex = 0
            Case SPI.SQI_SPEED.MHZ_20
                cb_sqi_clock.SelectedIndex = 1
            Case SPI.SQI_SPEED.MHZ_10
                cb_sqi_clock.SelectedIndex = 2
            Case SPI.SQI_SPEED.MHZ_5
                cb_sqi_clock.SelectedIndex = 3
            Case SPI.SQI_SPEED.MHZ_2
                cb_sqi_clock.SelectedIndex = 4
            Case SPI.SQI_SPEED.MHZ_1
                cb_sqi_clock.SelectedIndex = 5
            Case Else
                cb_sqi_clock.SelectedIndex = 0
        End Select
    End Sub

    Private Sub SPI_SaveMaximumClockSettings()
        Select Case cb_spi_clock.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_32
            Case 1
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_24
            Case 2
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_16
            Case 3
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_12
            Case 4
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_8
            Case 5
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_4
            Case 6
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_2
            Case 7
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_1
            Case Else
                FCUSB_IF.MySettings.SPI_CLOCK_MAX = SPI.SPI_SPEED.MHZ_32
        End Select
        Select Case cb_sqi_clock.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_40
            Case 1
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_20
            Case 2
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_10
            Case 3
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_5
            Case 4
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_2
            Case 5
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_1
            Case Else
                FCUSB_IF.MySettings.SQI_CLOCK_MAX = SPI.SQI_SPEED.MHZ_40
        End Select
    End Sub

    Private Sub Language_setup()
        lbl_read_cmd.Text = RM.GetString("settings_read_cmd")   '"Read command"
        RadioUseSpiAuto.Text = RM.GetString("settings_auto")       '"Use automatic settings"
        RadioUseSpiSettings.Text = RM.GetString("settings_specify")    '"Use these settings"
        gb_nand_general.Text = RM.GetString("settings_box_general")    '"General"
        gb_block_manager.Text = RM.GetString("settings_box_block")  '"Bad block manager"
        gb_block_layout.Text = RM.GetString("settings_box_layout") '"Main/spare area layout"
        cb_preserve.Text = RM.GetString("settings_preserve_mem")   '"Preserve memory areas (i.e. copy spare area prior to main area write operation)"
        cb_mismatch.Text = RM.GetString("settings_mismatch") '"On write mismatch, write data to next block"
        cb_badblock_disabled.Text = RM.GetString("settings_blk_disabled") '"Disabled"
        cb_badblock_enabled.Text = RM.GetString("settings_blk_enabled") '"Enabled (check for bad block markers)"
        lbl_1st_byte.Text = RM.GetString("settings_blk_1stbyte") '"1st byte:"
        lbl_6th_byte.Text = RM.GetString("settings_blk_6thbyte") '"6th byte:"
        cb_badmarker_1st_page1.Text = RM.GetString("settings_blk_1stpage") '"First spare page"
        cb_badmarker_1st_page2.Text = RM.GetString("settings_blk_2ndpage") '"Second spare page"
        cb_badmarker_1st_lastpage.Text = RM.GetString("settings_blk_lastpage") '"Last spare page"
        cb_badmarker_6th_page1.Text = RM.GetString("settings_blk_1stpage") '"First spare page"
        cb_badmarker_6th_page2.Text = RM.GetString("settings_blk_2ndpage") '"Second spare page"
        cb_spinand_disable_ecc.Text = RM.GetString("settings_disable_ecc") '"Disable SPI-NAND ECC generator"
        cb_nand_image_readverify.Text = RM.GetString("settings_nand_readverify") 'Use Read-Verify on 'Create Image'
        rb_mainspare_default.Text = RM.GetString("settings_seperate") '"Separate"
        rb_mainspare_segmented_4.Text = RM.GetString("settings_segmented") '"Segmented (4)"
        rb_mainspare_segmented_8.Text = RM.GetString("settings_segmented_8") '"Segmented (8)"
        lbl_nandecc_changes.Text = RM.GetString("nandecc_changes") '"* Changes take effect on device detect event"
        gb_nandecc_title.Text = RM.GetString("nandecc_groupbox") '"Software ECC Feature"
        If FCUSB_IF.MySettings.LanguageName = "Spanish" Then
            cb_badmarker_1st_page1.Location = New Point(64, 45)
            cb_badmarker_6th_page1.Location = New Point(64, 66)
            cb_badmarker_1st_lastpage.Location = New Point(362, 45)
        End If
    End Sub

    Private Sub FrmSettings_Closing(sender As Object, e As CancelEventArgs) Handles Me.Closing
        ECC_Feature_Save()
        FCUSB_IF.MySettings.DISABLE_SE = cbDisableSE.Checked
        If Not cbNORX8Mode.Checked Then
            FCUSB_IF.MySettings.NOR_X8_MODE = 0 'Disabled
        ElseIf rbX8UseByteMode.Checked Then
            FCUSB_IF.MySettings.NOR_X8_MODE = 1 'Use BYTE# and A-1
        ElseIf rbX8_UseDQ0_7_Only.Checked Then
            FCUSB_IF.MySettings.NOR_X8_MODE = 2 'Ignore DQ[8..15]
        End If
        If cb_ce_select.SelectedIndex = 0 Then
            FCUSB_IF.MySettings.MULTI_CE = 0 'Disable
        Else
            FCUSB_IF.MySettings.MULTI_CE = 17 + cb_ce_select.SelectedIndex
        End If
        SPI_SaveMaximumClockSettings()
        FCUSB_IF.MySettings.SPI_FASTREAD = rb_fastread_op.Checked
        CustomDevice_SaveSettings()
        FCUSB_IF.MySettings.NAND_Preserve = cb_preserve.Checked
        FCUSB_IF.MySettings.NAND_SkipBadBlock = cb_mismatch.Checked
        FCUSB_IF.MySettings.NAND_CE_SELECT = cbNandCE.SelectedIndex
        If cb_badblock_disabled.Checked Then
            FCUSB_IF.MySettings.NAND_BadBlockMode = BadBlockMarker.Disabled
        Else
            FCUSB_IF.MySettings.NAND_BadBlockMode = 0
            If cb_badmarker_1st_page1.Checked Then
                FCUSB_IF.MySettings.NAND_BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode Or (BadBlockMarker._1stByte_FirstPage)
            End If
            If cb_badmarker_1st_page2.Checked Then
                FCUSB_IF.MySettings.NAND_BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode Or (BadBlockMarker._1stByte_SecondPage)
            End If
            If cb_badmarker_1st_lastpage.Checked Then
                FCUSB_IF.MySettings.NAND_BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode Or (BadBlockMarker._1stByte_LastPage)
            End If
            If cb_badmarker_6th_page1.Checked Then
                FCUSB_IF.MySettings.NAND_BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode Or (BadBlockMarker._6thByte_FirstPage)
            End If
            If cb_badmarker_6th_page2.Checked Then
                FCUSB_IF.MySettings.NAND_BadBlockMode = FCUSB_IF.MySettings.NAND_BadBlockMode Or (BadBlockMarker._6thByte_SecondPage)
            End If
        End If
        If rb_mainspare_default.Checked Then
            FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Separated
        ElseIf rb_mainspare_segmented_4.Checked Then
            FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Segmented_4
        ElseIf rb_mainspare_segmented_8.Checked Then
            FCUSB_IF.MySettings.NAND_Layout = NandMemLayout.Segmented_8
        End If
        If rbNandWait_RBx.Checked Then
            FCUSB_IF.MySettings.NAND_UseRBx = True
        Else
            FCUSB_IF.MySettings.NAND_UseRBx = False
        End If
        'i2c tab
        Dim i2c_address As Byte = &HA0 'Initial address
        If cb_i2c_a2.Checked Then i2c_address = CByte(i2c_address Or (1 << 3))
        If cb_i2c_a1.Checked Then i2c_address = CByte(i2c_address Or (1 << 2))
        If cb_i2c_a0.Checked Then i2c_address = CByte(i2c_address Or (1 << 1))
        FCUSB_IF.MySettings.I2C_MEM_ADDRESS = i2c_address
        If txtI2CSlaveAddr.Enabled Then
            FCUSB_IF.MySettings.I2C_DEV_ADDRESS = txtI2CSlaveAddr.ByteData
        End If
        'swi
        Dim swi_address As Byte = 0
        If cb_swi_a2.Checked Then swi_address = CByte(swi_address Or (1 << 3))
        If cb_swi_a1.Checked Then swi_address = CByte(swi_address Or (1 << 2))
        If cb_swi_a0.Checked Then swi_address = CByte(swi_address Or (1 << 1))
        FCUSB_IF.MySettings.SWI_ADDRESS = swi_address

        If rb_speed_100khz.Checked Then
            FCUSB_IF.MySettings.I2C_SPEED = I2C_SPEED_MODE._100kHz
        ElseIf rb_speed_400khz.Checked Then
            FCUSB_IF.MySettings.I2C_SPEED = I2C_SPEED_MODE._400kHz
        ElseIf rb_speed_1mhz.Checked Then
            FCUSB_IF.MySettings.I2C_SPEED = I2C_SPEED_MODE._1MHz
        ElseIf rb_speed_50khz.Checked Then
            FCUSB_IF.MySettings.I2C_SPEED = I2C_SPEED_MODE._50kHz
        End If

        FCUSB_IF.MySettings.I2C_INDEX = (cb_i2c_device.SelectedIndex - 1)
        FCUSB_IF.MySettings.SPI_EEPROM = cb_spi_eeprom.SelectedItem.ToString
        FCUSB_IF.MySettings.PARALLEL_EEPROM = cb_parallel_eeprom.SelectedItem.ToString
        FCUSB_IF.MySettings.SPI_NAND_DISABLE_ECC = cb_spinand_disable_ecc.Checked
        FCUSB_IF.MySettings.NAND_Verify = cb_nand_image_readverify.Checked
        FCUSB_IF.MySettings.NAND_Speed = CType(cbNAND_Speed.SelectedIndex, NandMemSpeed)
        FCUSB_IF.MySettings.RETRY_WRITE_ATTEMPTS = cb_retry_write.SelectedIndex
        FCUSB_IF.MySettings.SREC_DATAMODE = CType(cbSrec.SelectedIndex, SREC.RECORD_DATAWIDTH)
        Microwire_Save()
        Select Case cb_jtag_tck_speed.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.JTAG_SPEED = JTAG.JTAG_SPEED._10MHZ
            Case 1
                FCUSB_IF.MySettings.JTAG_SPEED = JTAG.JTAG_SPEED._20MHZ
            Case 2
                FCUSB_IF.MySettings.JTAG_SPEED = JTAG.JTAG_SPEED._40MHZ
        End Select
        Dim s As String = cb_nor_read_access.SelectedItem.ToString
        FCUSB_IF.MySettings.NOR_READ_ACCESS = CInt(s.Substring(0, s.IndexOf(" ")))
        s = cb_nor_we_pulse.SelectedItem.ToString
        FCUSB_IF.MySettings.NOR_WE_PULSE = CInt(s.Substring(0, s.IndexOf(" ")))
        ParallelRawDevice_Save()
    End Sub

    Private Sub CustomDevice_LoadSettings()
        If FCUSB_IF.MySettings.SPI_USER.USE_AUTO_DETECT Then
            RadioUseSpiAuto.Checked = True
            group_custom.Enabled = False
        Else
            RadioUseSpiSettings.Checked = True
            group_custom.Enabled = True
        End If
        op_read.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_READ - 1)
        op_fastread.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_FAST_READ - 1)
        op_prog.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_PROG - 1)
        op_sectorerase.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_SE - 1)
        op_we.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_WREN - 1)
        op_ce.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_BE - 1)
        op_rs.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_RDSR - 1)
        op_ws.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_WRSR - 1)
        op_ewsr.SelectedIndex = (FCUSB_IF.MySettings.SPI_USER.CMD_EWSR - 1)
        SPICUSTOM_SetDensity(CUInt(FCUSB_IF.MySettings.SPI_USER.FLASH_SIZE))
        Select Case FCUSB_IF.MySettings.SPI_USER.ADDRESSBITS
            Case 16
                cb_addr_size.SelectedIndex = 0
            Case 24
                cb_addr_size.SelectedIndex = 1
            Case 32
                cb_addr_size.SelectedIndex = 2
        End Select
        Select Case FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE
            Case 0 'Erase not required
                cb_erase_size.SelectedIndex = 0
            Case FlashMemory.Kb016
                cb_erase_size.SelectedIndex = 1
            Case FlashMemory.Kb064
                cb_erase_size.SelectedIndex = 2
            Case FlashMemory.Kb128
                cb_erase_size.SelectedIndex = 3
            Case FlashMemory.Kb256
                cb_erase_size.SelectedIndex = 4
            Case FlashMemory.Kb512
                cb_erase_size.SelectedIndex = 5
            Case FlashMemory.Mb001
                cb_erase_size.SelectedIndex = 6
            Case FlashMemory.Mb002
                cb_erase_size.SelectedIndex = 7
        End Select
        Select Case FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE
            Case 8
                cb_page_size.SelectedIndex = 0
            Case 16
                cb_page_size.SelectedIndex = 1
            Case 32
                cb_page_size.SelectedIndex = 2
            Case 64
                cb_page_size.SelectedIndex = 3
            Case 128
                cb_page_size.SelectedIndex = 4
            Case 256
                cb_page_size.SelectedIndex = 5
            Case 512
                cb_page_size.SelectedIndex = 6
            Case 1024
                cb_page_size.SelectedIndex = 7
        End Select
        Select Case DirectCast(FCUSB_IF.MySettings.SPI_USER.PROG_MODE, SPI_PROG)
            Case SPI_PROG.PageMode
                cb_prog_mode.SelectedIndex = 0
                cb_spare.Enabled = False
            Case SPI_PROG.AAI_Byte
                cb_prog_mode.SelectedIndex = 1
                cb_spare.Enabled = False
            Case SPI_PROG.AAI_Word
                cb_prog_mode.SelectedIndex = 2
                cb_spare.Enabled = False
            Case SPI_PROG.Atmel45Series
                cb_prog_mode.SelectedIndex = 3
                cb_spare.Enabled = True
        End Select
        cbENWS.Checked = FCUSB_IF.MySettings.SPI_USER.SEND_EWSR
        Dim spare_bytes As Integer = 0
        If FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED > 0 Then
            spare_bytes = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED - FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE
        End If
        Select Case spare_bytes
            Case 0
                cb_spare.SelectedIndex = 0
            Case 8
                cb_spare.SelectedIndex = 1
            Case 16
                cb_spare.SelectedIndex = 2
            Case 32
                cb_spare.SelectedIndex = 3
            Case 64
                cb_spare.SelectedIndex = 4
            Case 128
                cb_spare.SelectedIndex = 5
        End Select
    End Sub

    Private Sub CustomDevice_SaveSettings()
        FCUSB_IF.MySettings.SPI_USER.USE_AUTO_DETECT = RadioUseSpiAuto.Checked
        FCUSB_IF.MySettings.SPI_USER.CMD_READ = CByte(op_read.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_FAST_READ = CByte(op_fastread.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_PROG = CByte(op_prog.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_SE = CByte(op_sectorerase.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_WREN = CByte(op_we.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_BE = CByte(op_ce.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_RDSR = CByte(op_rs.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_WRSR = CByte(op_ws.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.CMD_EWSR = CByte(op_ewsr.SelectedIndex + 1)
        FCUSB_IF.MySettings.SPI_USER.FLASH_SIZE = SPICUSTOM_GetDensity()
        Select Case cb_addr_size.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_USER.ADDRESSBITS = 16
            Case 1
                FCUSB_IF.MySettings.SPI_USER.ADDRESSBITS = 24
            Case 2
                FCUSB_IF.MySettings.SPI_USER.ADDRESSBITS = 32
        End Select
        Select Case cb_erase_size.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = 0
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.NotRequired  'Not required
            Case 1
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Kb032
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 2
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Kb064
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 3
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Kb128
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 4
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Kb256
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 5
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Kb512
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 6
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Mb001
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
            Case 7
                FCUSB_IF.MySettings.SPI_USER.ERASE_SIZE = FlashMemory.Mb002
                FCUSB_IF.MySettings.SPI_USER.ERASE_REQUIRED = EraseRequirement.BySector
        End Select
        Select Case cb_page_size.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 8
            Case 1
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 16
            Case 2
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 32
            Case 3
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 64
            Case 4
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 128
            Case 5
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 256
            Case 6
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 512
            Case 7
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE = 1024
        End Select
        Select Case cb_prog_mode.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_USER.PROG_MODE = SPI_PROG.PageMode
            Case 1
                FCUSB_IF.MySettings.SPI_USER.PROG_MODE = SPI_PROG.AAI_Byte
            Case 2
                FCUSB_IF.MySettings.SPI_USER.PROG_MODE = SPI_PROG.AAI_Word
            Case 3
                FCUSB_IF.MySettings.SPI_USER.PROG_MODE = SPI_PROG.Atmel45Series
        End Select
        FCUSB_IF.MySettings.SPI_USER.SEND_EWSR = cbENWS.Checked
        Select Case cb_spare.SelectedIndex
            Case 0
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = 0
            Case 1
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE + 8US
            Case 2
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE + 16US
            Case 3
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE + 32US
            Case 4
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE + 64US
            Case 5
                FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE_EXTENDED = FCUSB_IF.MySettings.SPI_USER.PAGE_SIZE + 128US
        End Select
    End Sub

    Private Sub SPICUSTOM_SetDensity(size As UInt32)
        Select Case size
            Case FlashMemory.Mb001
                cb_chip_size.SelectedIndex = 0
            Case FlashMemory.Mb002
                cb_chip_size.SelectedIndex = 1
            Case FlashMemory.Mb004
                cb_chip_size.SelectedIndex = 2
            Case FlashMemory.Mb008
                cb_chip_size.SelectedIndex = 3
            Case FlashMemory.Mb016
                cb_chip_size.SelectedIndex = 4
            Case FlashMemory.Mb032
                cb_chip_size.SelectedIndex = 5
            Case FlashMemory.Mb064
                cb_chip_size.SelectedIndex = 6
            Case FlashMemory.Mb128
                cb_chip_size.SelectedIndex = 7
            Case FlashMemory.Mb256
                cb_chip_size.SelectedIndex = 8
            Case FlashMemory.Mb256
                cb_chip_size.SelectedIndex = 9
            Case FlashMemory.Gb001
                cb_chip_size.SelectedIndex = 10
            Case FlashMemory.Gb002
                cb_chip_size.SelectedIndex = 11
        End Select
    End Sub

    Private Function SPICUSTOM_GetDensity() As UInt32
        Select Case cb_chip_size.SelectedIndex
            Case 0 '1 Mbit
                Return FlashMemory.Mb001
            Case 1 '2 Mbit
                Return FlashMemory.Mb002
            Case 2 '4 Mbit
                Return FlashMemory.Mb004
            Case 3 '8 Mbit
                Return FlashMemory.Mb008
            Case 4 '16 Mbit
                Return FlashMemory.Mb016
            Case 5 '32 Mbit
                Return FlashMemory.Mb032
            Case 6 '64 Mbit
                Return FlashMemory.Mb064
            Case 7 '128 Mbit
                Return FlashMemory.Mb128
            Case 8 '256 Mbit
                Return FlashMemory.Mb256
            Case 9 '512 Mbit
                Return FlashMemory.Mb512
            Case 10 '1 Gbit
                Return FlashMemory.Gb001
            Case 11 '2 Gbit
                Return FlashMemory.Gb002
        End Select
        Return FlashMemory.Mb001
    End Function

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

    Private Sub RadioUseSpiAuto_CheckedChanged(sender As Object, e As EventArgs) Handles RadioUseSpiAuto.CheckedChanged
        If RadioUseSpiAuto.Checked Then
            group_custom.Enabled = False
        Else
            group_custom.Enabled = True
        End If
    End Sub

    Private Sub RadioUseSpiSettings_CheckedChanged(sender As Object, e As EventArgs) Handles RadioUseSpiSettings.CheckedChanged
        If RadioUseSpiAuto.Checked Then
            group_custom.Enabled = False
        Else
            group_custom.Enabled = True
        End If
    End Sub

    Private Sub cb_prog_mode_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cb_prog_mode.SelectedIndexChanged
        If cb_prog_mode.SelectedIndex = 3 Then
            cb_spare.Enabled = True
        Else
            cb_spare.Enabled = False
        End If
    End Sub

    Private Sub Setup_I2C_SWI_tab()
        Try
            cb_i2c_a2.Checked = False
            cb_i2c_a1.Checked = False
            cb_i2c_a0.Checked = False
            If ((FCUSB_IF.MySettings.I2C_MEM_ADDRESS And (1 << 3)) > 0) Then
                cb_i2c_a2.Checked = True
            End If
            If ((FCUSB_IF.MySettings.I2C_MEM_ADDRESS And (1 << 2)) > 0) Then
                cb_i2c_a1.Checked = True
            End If
            If ((FCUSB_IF.MySettings.I2C_MEM_ADDRESS And (1 << 1)) > 0) Then
                cb_i2c_a0.Checked = True
            End If
            cb_swi_a2.Checked = False
            cb_swi_a1.Checked = False
            cb_swi_a0.Checked = False
            If ((FCUSB_IF.MySettings.SWI_ADDRESS And (1 << 3)) > 0) Then
                cb_swi_a2.Checked = True
            End If
            If ((FCUSB_IF.MySettings.SWI_ADDRESS And (1 << 2)) > 0) Then
                cb_swi_a1.Checked = True
            End If
            If ((FCUSB_IF.MySettings.SWI_ADDRESS And (1 << 1)) > 0) Then
                cb_swi_a0.Checked = True
            End If
            Dim i2c_if As New I2C_Programmer(Nothing, Nothing)
            cb_i2c_device.Items.Add("(Not selected)")
            For Each i2c_eeprom In i2c_if.I2C_DEVICE_LIST
                If i2c_eeprom.DeviceType = I2CDeviceType.Skyworks Then
                    cb_i2c_device.Items.Add(i2c_eeprom.NAME)
                Else
                    Dim dev_size_str As String
                    If i2c_eeprom.FLASH_SIZE >= 1024 Then
                        dev_size_str = (i2c_eeprom.FLASH_SIZE / 1024).ToString & "K"
                    Else
                        dev_size_str = i2c_eeprom.FLASH_SIZE.ToString
                    End If
                    Dim dev_name As String = (dev_size_str & " bytes ").PadRight(12, " "c)
                    cb_i2c_device.Items.Add(dev_name & " (" & i2c_eeprom.NAME & ")")
                End If
            Next
            txtI2CSlaveAddr.ByteData = FCUSB_IF.MySettings.I2C_DEV_ADDRESS
            cb_i2c_device.SelectedIndex = (FCUSB_IF.MySettings.I2C_INDEX + 1)
            Select Case FCUSB_IF.MySettings.I2C_SPEED
                Case I2C_SPEED_MODE._50kHz
                    rb_speed_50khz.Checked = True
                Case I2C_SPEED_MODE._100kHz
                    rb_speed_100khz.Checked = True
                Case I2C_SPEED_MODE._400kHz
                    rb_speed_400khz.Checked = True
                Case I2C_SPEED_MODE._1MHz
                    rb_speed_1mhz.Checked = True
            End Select
        Catch ex As Exception
            txtI2CSlaveAddr.ByteData = &HA0
            cb_i2c_device.SelectedIndex = 0
            rb_speed_100khz.Checked = True
        End Try
    End Sub

    Private Sub SetupSerialEEPROM()
        cb_spi_eeprom.Items.Add("(Not selected)") 'Index 0
        Dim SPI_EEPROM_LIST() As SPI_NOR = FCUSB_IF.MyDatabase.GetDevices_SERIAL_EEPROM()
        Dim selected_index As Integer = 0
        Dim counter As Integer = 0
        For Each item In SPI_EEPROM_LIST
            counter += 1
            If item.NAME.Equals(FCUSB_IF.MySettings.SPI_EEPROM) Then
                selected_index = counter
            End If
            cb_spi_eeprom.Items.Add(item.NAME)
        Next
        cb_spi_eeprom.SelectedIndex = selected_index
    End Sub

    Private Sub SetupParallelEEPROM()
        cb_parallel_eeprom.Items.Add("(Not selected)") 'Index 0
        Dim EEPROM_LIST() As P_NOR = FCUSB_IF.MyDatabase.GetDevices_PARALLEL_EEPROM()
        Dim selected_index As Integer = 0
        Dim counter As Integer = 0
        For Each item In EEPROM_LIST
            counter += 1
            If item.NAME.Equals(FCUSB_IF.MySettings.PARALLEL_EEPROM) Then
                selected_index = counter
            End If
            cb_parallel_eeprom.Items.Add(item.NAME)
        Next
        cb_parallel_eeprom.SelectedIndex = selected_index
    End Sub

    Private Sub ParallelRawDevice_Load()
        Dim ROMs() = FCUSB_IF.MyDatabase.GetFlashDevices(MemoryType.PARALLEL_RAW)
        For Each rom_dev As P_RAW In ROMs
            cbRawDevice.Items.Add(rom_dev.NAME)
        Next
        cbRawDevice.SelectedIndex = FCUSB_IF.MySettings.PARALLEL_RAW_INDEX
        If FCUSB_IF.MySettings.PARALLEL_RAW_TYPE = 1 Then
            rbRawDeviceRom.Checked = True
        ElseIf FCUSB_IF.MySettings.PARALLEL_RAW_TYPE = 2 Then
            rbRawDeviceRam.Checked = True
        Else
            rbRawDeviceRom.Checked = True
        End If
    End Sub

    Private Sub ParallelRawDevice_Save()
        Dim ROMs() = FCUSB_IF.MyDatabase.GetFlashDevices(MemoryType.PARALLEL_RAW)
        FCUSB_IF.MySettings.PARALLEL_RAW_INDEX = cbRawDevice.SelectedIndex
        If rbRawDeviceRom.Checked Then
            FCUSB_IF.MySettings.PARALLEL_RAW_TYPE = 1
        ElseIf rbRawDeviceRam.Checked Then
            FCUSB_IF.MySettings.PARALLEL_RAW_TYPE = 2
        End If
    End Sub

    Private Sub rb_mainspare_default_CheckedChanged(sender As Object, e As EventArgs) Handles rb_mainspare_default.CheckedChanged
        If rb_mainspare_default.Checked Then
            nand_box.Image = My.Resources.nand_page_seperate
        End If
    End Sub

    Private Sub rb_mainspare_segmented_CheckedChanged(sender As Object, e As EventArgs) Handles rb_mainspare_segmented_4.CheckedChanged
        If rb_mainspare_segmented_4.Checked Then
            nand_box.Image = My.Resources.nand_page_segmented
        End If
    End Sub

    Private Sub rb_mainspare_segmented_8_CheckedChanged(sender As Object, e As EventArgs) Handles rb_mainspare_segmented_8.CheckedChanged
        If rb_mainspare_segmented_8.Checked Then
            nand_box.Image = My.Resources.nand_page_segmented_8
        End If
    End Sub

    Private Sub cb_badblock_disabled_CheckedChanged(sender As Object, e As EventArgs) Handles cb_badblock_disabled.CheckedChanged
        If cb_badblock_disabled.Checked Then
            cb_badmarker_1st_page1.Enabled = False
            cb_badmarker_1st_page2.Enabled = False
            cb_badmarker_1st_lastpage.Enabled = False
            cb_badmarker_6th_page1.Enabled = False
            cb_badmarker_6th_page2.Enabled = False
        End If
    End Sub

    Private Sub cb_badblock_enabled_CheckedChanged(sender As Object, e As EventArgs) Handles cb_badblock_enabled.CheckedChanged
        If cb_badblock_enabled.Checked Then
            cb_badmarker_1st_page1.Enabled = True
            cb_badmarker_1st_page2.Enabled = True
            cb_badmarker_1st_lastpage.Enabled = True
            cb_badmarker_6th_page1.Enabled = True
            cb_badmarker_6th_page2.Enabled = True
        End If
    End Sub

    Private Sub Microwire_Init()
        cb_s93_org.SelectedIndex = FCUSB_IF.MySettings.S93_DEVICE_ORG
        Dim s93_devices() As FlashMemory.Device = FCUSB_IF.MyDatabase.GetFlashDevices(FlashMemory.MemoryType.SERIAL_MICROWIRE)
        Me.cb_s93_devices.Items.Add("(Not Selected)")
        Me.cb_s93_devices.Items.AddRange(s93_devices)
        If Not FCUSB_IF.MySettings.S93_DEVICE.Equals("") Then
            cb_s93_org.Enabled = True
            Dim i As Integer = 0
            For Each item In Me.cb_s93_devices.Items
                If item.ToString.Equals(FCUSB_IF.MySettings.S93_DEVICE) Then
                    cb_s93_devices.SelectedIndex = i
                    Exit Sub
                End If
                i += 1
            Next
        End If
        cb_s93_org.Enabled = False
        cb_s93_devices.SelectedIndex = 0
    End Sub

    Private Sub Microwire_Save()
        If (cb_s93_devices.SelectedIndex > 0) Then
            Dim s93 As FlashMemory.MICROWIRE = CType(cb_s93_devices.SelectedItem, FlashMemory.MICROWIRE)
            FCUSB_IF.MySettings.S93_DEVICE = s93.NAME
        Else
            FCUSB_IF.MySettings.S93_DEVICE = ""
        End If
        FCUSB_IF.MySettings.S93_DEVICE_ORG = cb_s93_org.SelectedIndex
    End Sub

    Private Sub Cb_s93_devices_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cb_s93_devices.SelectedIndexChanged
        If (cb_s93_devices.SelectedIndex > 0) Then
            Dim s93 As FlashMemory.MICROWIRE = CType(cb_s93_devices.SelectedItem, FlashMemory.MICROWIRE)
            lbl_s93_size.Text = "Device Size: " & s93.FLASH_SIZE.ToString & " bytes"
            lbl_s93_size.Visible = True
            If s93.X8_ADDRSIZE = 0 And (Not s93.X16_ADDRSIZE = 0) Then 'X16 only
                cb_s93_org.Enabled = False
                cb_s93_org.SelectedIndex = 1
            ElseIf (Not s93.X8_ADDRSIZE = 0) And s93.X16_ADDRSIZE = 0 Then 'X8 only
                cb_s93_org.Enabled = False
                cb_s93_org.SelectedIndex = 0
            Else 'X8 or X16
                cb_s93_org.Enabled = True
                If FCUSB_IF.MySettings.S93_DEVICE_ORG = 0 Then
                    cb_s93_org.SelectedIndex = 0 'X8
                Else
                    cb_s93_org.SelectedIndex = 1 'X16
                End If
            End If
        Else
            cb_s93_org.Enabled = False
            lbl_s93_size.Visible = False
        End If
    End Sub

#Region "ECC Feature"

    Private Sub ECC_Feature_Load()
        lv_nand_type.Items.Clear()
        If NAND_ECC_CFG IsNot Nothing AndAlso NAND_ECC_CFG.Length > 0 Then
            For i = 1 To NAND_ECC_CFG.Length
                Dim lv As ListViewItem = ECC_CreateLV(NAND_ECC_CFG(i - 1))
                lv.SubItems(1).Text = i.ToString
                lv_nand_type.Items.Add(lv)
            Next
        End If
        cb_ecc_feature.Checked = FCUSB_IF.MySettings.ECC_FEATURE_ENABLED
        ECC_Features_EnableEvent()
    End Sub

    Private Sub ECC_Feature_Save()
        Dim entry_list As New List(Of ECC_Configuration_Entry)
        For Each lv As ListViewItem In lv_nand_type.Items
            Dim nand_ecc_cfg As ECC_Configuration_Entry = CType(lv.Tag, ECC_Configuration_Entry)
            entry_list.Add(nand_ecc_cfg)
        Next
        If entry_list.Count = 0 Then
            NAND_ECC_CFG = Nothing
        Else
            NAND_ECC_CFG = entry_list.ToArray()
        End If
    End Sub

    Private Function ECC_CreateLV(ecc_entry As ECC_Configuration_Entry) As ListViewItem
        Dim AlgorithmStr As String = ""
        Select Case ecc_entry.Algorithm
            Case ecc_algorithum.hamming
                AlgorithmStr = "Hamming"
            Case ecc_algorithum.reedsolomon
                AlgorithmStr = "Reed-Solomon"
            Case ecc_algorithum.bch
                AlgorithmStr = "Binary BCH"
            Case ecc_algorithum.dhara
                AlgorithmStr = "Dhara BCH"
        End Select
        Dim lv As New ListViewItem
        If ecc_entry.Selected Then
            lv.Text = "X"
        Else
            lv.Text = ""
        End If
        lv.SubItems.Add(" ") 'Index
        lv.SubItems.Add(AlgorithmStr)
        lv.SubItems.Add(ecc_entry.ChunkSize.ToString())
        lv.SubItems.Add(CStr(ecc_entry.BitError))
        If ecc_entry.Algorithm = ecc_algorithum.reedsolomon Then
            lv.SubItems.Add(ecc_entry.RsSymSize.ToString)
        Else
            lv.SubItems.Add("")
        End If
        If ecc_entry.ECC_Reverse Then
            lv.SubItems.Add("True")
        Else
            lv.SubItems.Add("False")
        End If
        lv.SubItems.Add(ecc_entry.InitialOffset.ToString())
        lv.SubItems.Add(ecc_entry.Spacing.ToString())
        lv.Tag = ecc_entry
        Return lv
    End Function

    Private Sub lv_nand_type_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lv_nand_type.SelectedIndexChanged
        If lv_nand_type.SelectedItems IsNot Nothing AndAlso lv_nand_type.SelectedItems.Count > 0 Then
            Dim lv As ListViewItem = lv_nand_type.SelectedItems(0)
            Dim nand_ecc_cfg As ECC_Configuration_Entry = CType(lv.Tag, ECC_Configuration_Entry)
            If nand_ecc_cfg.Selected Then
                cmdEccSelect.Text = "Unselect"
            Else
                cmdEccSelect.Text = "Select"
            End If
            cmdEccRemove.Enabled = True
            cmdEccSelect.Enabled = True
            Dim size = nand_ecc_cfg.GetEccSize()
            lblChunkSize.Text = String.Format("Profile uses {0} bytes of ECC per chunk", size)
            lblChunkSize.Visible = True
        Else
            cmdEccRemove.Enabled = False
            cmdEccSelect.Enabled = False
            lblChunkSize.Visible = False
            cmdEccSelect.Text = "Select"
        End If
    End Sub

    Private Sub cb_ecc_feature_CheckedChanged(sender As Object, e As EventArgs) Handles cb_ecc_feature.CheckedChanged
        ECC_Features_EnableEvent()
    End Sub

    Private Sub ECC_Features_EnableEvent()
        If cb_ecc_feature.Checked Then
            FCUSB_IF.MySettings.ECC_FEATURE_ENABLED = True
            lv_nand_type.Enabled = True
            cmdEccAdd.Enabled = True
            cmdEccRemove.Enabled = True
            cmdEccSelect.Enabled = True
        Else
            FCUSB_IF.MySettings.ECC_FEATURE_ENABLED = False
            lv_nand_type.Enabled = False
            lv_nand_type.SelectedItems.Clear()
            cmdEccAdd.Enabled = False
            cmdEccRemove.Enabled = False
            cmdEccSelect.Enabled = False
        End If
    End Sub

    Private Sub cmdEccAdd_Click(sender As Object, e As EventArgs) Handles cmdEccAdd.Click
        Dim f As New FrmECC
        If (f.ShowDialog = DialogResult.OK) Then
            Dim lv As ListViewItem = ECC_CreateLV(f.MyConfiguration)
            lv.SubItems(1).Text = (lv_nand_type.Items.Count + 1).ToString
            lv_nand_type.Items.Add(lv)
        End If
    End Sub

    Private Sub cmdEccRemove_Click(sender As Object, e As EventArgs) Handles cmdEccRemove.Click
        If lv_nand_type.SelectedItems IsNot Nothing AndAlso lv_nand_type.SelectedItems.Count > 0 Then
            Dim entry_index As Integer = lv_nand_type.SelectedIndices(0)
            lv_nand_type.Items.RemoveAt(entry_index)
        End If
    End Sub

    Private Sub lv_nand_type_MouseDoubleClick(sender As Object, e As MouseEventArgs) Handles lv_nand_type.MouseDoubleClick
        If lv_nand_type.SelectedItems IsNot Nothing AndAlso lv_nand_type.SelectedItems.Count > 0 Then
            Dim lv As ListViewItem = lv_nand_type.SelectedItems(0)
            Dim entry_index As Integer = lv_nand_type.SelectedIndices(0)
            Dim cfg As ECC_Configuration_Entry = CType(lv.Tag, ECC_Configuration_Entry)
            Dim f As New FrmECC(cfg)
            If (f.ShowDialog = DialogResult.OK) Then
                NAND_ECC_CFG(entry_index) = f.MyConfiguration
                ECC_Feature_Load()
            End If
        End If
    End Sub

    Private Sub Dyn_OkClick(sender As Object, e As EventArgs)
        Dim SendFrm As Form = DirectCast(sender, Control).FindForm
        SendFrm.DialogResult = DialogResult.OK
    End Sub

    Private Sub Dyn_KeyPress(sender As Object, e As KeyPressEventArgs)
        If e.KeyChar = vbCr Then
            Dyn_OkClick(sender, Nothing)
            e.Handled = True
        End If
    End Sub

    Private Sub cmdSelect_Click(sender As Object, e As EventArgs) Handles cmdEccSelect.Click
        If lv_nand_type.SelectedItems IsNot Nothing AndAlso lv_nand_type.SelectedItems.Count > 0 Then
            Dim lv As ListViewItem = lv_nand_type.SelectedItems(0)
            Dim nand_ecc_cfg As ECC_Configuration_Entry = CType(lv.Tag, ECC_Configuration_Entry)
            Dim IsSelected As Boolean = nand_ecc_cfg.Selected
            ECC_Table_Unselectall()
            If Not IsSelected Then
                nand_ecc_cfg.Selected = True
                lv.Text = "X"
                cmdEccSelect.Text = "Unselect"
            Else
                cmdEccSelect.Text = "Select"
            End If
        End If
    End Sub

    Private Sub ECC_Table_Unselectall()
        For Each lv As ListViewItem In lv_nand_type.Items
            Dim nand_ecc_cfg As ECC_Configuration_Entry = CType(lv.Tag, ECC_Configuration_Entry)
            nand_ecc_cfg.Selected = False
            lv.Text = ""
        Next
        lv_nand_type.Refresh()
    End Sub

#End Region

    Private Sub cb_i2c_device_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cb_i2c_device.SelectedIndexChanged
        txtI2CSlaveAddr.Enabled = False
        If cb_i2c_device.SelectedIndex = 0 Then
            cb_i2c_a2.Enabled = False
            cb_i2c_a1.Enabled = False
            cb_i2c_a0.Enabled = False
        Else
            Dim i2c_if As New I2C_Programmer(Nothing, Nothing)
            Dim dev_name As String = cb_i2c_device.SelectedItem.ToString()
            i2c_if.SelectDeviceIndex(CInt(cb_i2c_device.SelectedIndex - 1))
            Dim I2C_Device = DirectCast(i2c_if.GetDevice(), I2C_DEVICE)
            If I2C_Device.DeviceType = I2CDeviceType.EEPROM Then
                cb_i2c_a2.Enabled = True
                cb_i2c_a1.Enabled = True
                cb_i2c_a0.Enabled = True
            Else
                txtI2CSlaveAddr.Enabled = True
                cb_i2c_a2.Enabled = False
                cb_i2c_a1.Enabled = False
                cb_i2c_a0.Enabled = False
            End If
        End If
    End Sub

    Private Sub cbNORX8Mode_CheckedChanged(sender As Object, e As EventArgs) Handles cbNORX8Mode.CheckedChanged
        If cbNORX8Mode.Checked Then
            rbX8UseByteMode.Enabled = True
            rbX8_UseDQ0_7_Only.Enabled = True
        Else
            rbX8UseByteMode.Enabled = False
            rbX8_UseDQ0_7_Only.Enabled = False
        End If
    End Sub

End Class