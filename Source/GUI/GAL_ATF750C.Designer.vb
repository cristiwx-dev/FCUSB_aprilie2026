<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class GAL_ATF750C
    Inherits System.Windows.Forms.UserControl

    'UserControl overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.cmdJED_Program = New System.Windows.Forms.Button()
        Me.gbJED = New System.Windows.Forms.GroupBox()
        Me.gbBitstream = New System.Windows.Forms.GroupBox()
        Me.cmdBitstreamVerify = New System.Windows.Forms.Button()
        Me.cmdBitstreamRead = New System.Windows.Forms.Button()
        Me.cmdBitstream_Program = New System.Windows.Forms.Button()
        Me.gbDetect = New System.Windows.Forms.GroupBox()
        Me.cmdSecure = New System.Windows.Forms.Button()
        Me.cmdEraseDevice = New System.Windows.Forms.Button()
        Me.cmdDetect = New System.Windows.Forms.Button()
        Me.gbJED.SuspendLayout()
        Me.gbBitstream.SuspendLayout()
        Me.gbDetect.SuspendLayout()
        Me.SuspendLayout()
        '
        'cmdJED_Program
        '
        Me.cmdJED_Program.Location = New System.Drawing.Point(20, 33)
        Me.cmdJED_Program.Name = "cmdJED_Program"
        Me.cmdJED_Program.Size = New System.Drawing.Size(75, 23)
        Me.cmdJED_Program.TabIndex = 1
        Me.cmdJED_Program.Text = "Program"
        Me.cmdJED_Program.UseVisualStyleBackColor = True
        '
        'gbJED
        '
        Me.gbJED.Controls.Add(Me.cmdJED_Program)
        Me.gbJED.Location = New System.Drawing.Point(3, 86)
        Me.gbJED.Name = "gbJED"
        Me.gbJED.Size = New System.Drawing.Size(299, 74)
        Me.gbJED.TabIndex = 3
        Me.gbJED.TabStop = False
        Me.gbJED.Text = "JED File"
        '
        'gbBitstream
        '
        Me.gbBitstream.Controls.Add(Me.cmdBitstreamVerify)
        Me.gbBitstream.Controls.Add(Me.cmdBitstreamRead)
        Me.gbBitstream.Controls.Add(Me.cmdBitstream_Program)
        Me.gbBitstream.Location = New System.Drawing.Point(3, 166)
        Me.gbBitstream.Name = "gbBitstream"
        Me.gbBitstream.Size = New System.Drawing.Size(299, 74)
        Me.gbBitstream.TabIndex = 4
        Me.gbBitstream.TabStop = False
        Me.gbBitstream.Text = "Bitstream File"
        '
        'cmdBitstreamVerify
        '
        Me.cmdBitstreamVerify.Location = New System.Drawing.Point(199, 33)
        Me.cmdBitstreamVerify.Name = "cmdBitstreamVerify"
        Me.cmdBitstreamVerify.Size = New System.Drawing.Size(75, 23)
        Me.cmdBitstreamVerify.TabIndex = 3
        Me.cmdBitstreamVerify.Text = "Verify"
        Me.cmdBitstreamVerify.UseVisualStyleBackColor = True
        '
        'cmdBitstreamRead
        '
        Me.cmdBitstreamRead.Location = New System.Drawing.Point(108, 33)
        Me.cmdBitstreamRead.Name = "cmdBitstreamRead"
        Me.cmdBitstreamRead.Size = New System.Drawing.Size(75, 23)
        Me.cmdBitstreamRead.TabIndex = 2
        Me.cmdBitstreamRead.Text = "Read"
        Me.cmdBitstreamRead.UseVisualStyleBackColor = True
        '
        'cmdBitstream_Program
        '
        Me.cmdBitstream_Program.Location = New System.Drawing.Point(20, 33)
        Me.cmdBitstream_Program.Name = "cmdBitstream_Program"
        Me.cmdBitstream_Program.Size = New System.Drawing.Size(75, 23)
        Me.cmdBitstream_Program.TabIndex = 1
        Me.cmdBitstream_Program.Text = "Program"
        Me.cmdBitstream_Program.UseVisualStyleBackColor = True
        '
        'gbDetect
        '
        Me.gbDetect.Controls.Add(Me.cmdSecure)
        Me.gbDetect.Controls.Add(Me.cmdEraseDevice)
        Me.gbDetect.Controls.Add(Me.cmdDetect)
        Me.gbDetect.Location = New System.Drawing.Point(3, 6)
        Me.gbDetect.Name = "gbDetect"
        Me.gbDetect.Size = New System.Drawing.Size(299, 74)
        Me.gbDetect.TabIndex = 5
        Me.gbDetect.TabStop = False
        Me.gbDetect.Text = "Status"
        '
        'cmdSecure
        '
        Me.cmdSecure.Location = New System.Drawing.Point(199, 28)
        Me.cmdSecure.Name = "cmdSecure"
        Me.cmdSecure.Size = New System.Drawing.Size(75, 23)
        Me.cmdSecure.TabIndex = 3
        Me.cmdSecure.Text = "Secure"
        Me.cmdSecure.UseVisualStyleBackColor = True
        '
        'cmdEraseDevice
        '
        Me.cmdEraseDevice.Location = New System.Drawing.Point(108, 28)
        Me.cmdEraseDevice.Name = "cmdEraseDevice"
        Me.cmdEraseDevice.Size = New System.Drawing.Size(75, 23)
        Me.cmdEraseDevice.TabIndex = 2
        Me.cmdEraseDevice.Text = "Erase"
        Me.cmdEraseDevice.UseVisualStyleBackColor = True
        '
        'cmdDetect
        '
        Me.cmdDetect.Location = New System.Drawing.Point(20, 28)
        Me.cmdDetect.Name = "cmdDetect"
        Me.cmdDetect.Size = New System.Drawing.Size(75, 23)
        Me.cmdDetect.TabIndex = 1
        Me.cmdDetect.Text = "Detect"
        Me.cmdDetect.UseVisualStyleBackColor = True
        '
        'ATMEL_ATF750C
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.gbDetect)
        Me.Controls.Add(Me.gbBitstream)
        Me.Controls.Add(Me.gbJED)
        Me.Name = "ATMEL_ATF750C"
        Me.Size = New System.Drawing.Size(309, 251)
        Me.gbJED.ResumeLayout(False)
        Me.gbBitstream.ResumeLayout(False)
        Me.gbDetect.ResumeLayout(False)
        Me.ResumeLayout(False)

    End Sub
    Friend WithEvents cmdJED_Program As Button
    Friend WithEvents gbJED As GroupBox
    Friend WithEvents gbBitstream As GroupBox
    Friend WithEvents cmdBitstreamRead As Button
    Friend WithEvents cmdBitstream_Program As Button
    Friend WithEvents gbDetect As GroupBox
    Friend WithEvents cmdDetect As Button
    Friend WithEvents cmdEraseDevice As Button
    Friend WithEvents cmdSecure As Button
    Friend WithEvents cmdBitstreamVerify As Button
End Class
