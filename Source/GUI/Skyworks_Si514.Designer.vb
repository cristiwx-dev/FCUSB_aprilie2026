<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Skyworks_Si514
    Inherits System.Windows.Forms.UserControl

    'UserControl overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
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
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.PictureBox1 = New System.Windows.Forms.PictureBox()
        Me.TrackFreq = New System.Windows.Forms.TrackBar()
        Me.cmdProgramFreq = New System.Windows.Forms.Button()
        Me.lblHertz = New System.Windows.Forms.Label()
        Me.txtFrequency = New DoxBoxes.Uint32Box()
        CType(Me.PictureBox1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.TrackFreq, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'PictureBox1
        '
        Me.PictureBox1.Image = Global.FlashcatUSB.My.Resources.Resources.skyworks_logo
        Me.PictureBox1.Location = New System.Drawing.Point(16, 1)
        Me.PictureBox1.Name = "PictureBox1"
        Me.PictureBox1.Size = New System.Drawing.Size(369, 133)
        Me.PictureBox1.TabIndex = 0
        Me.PictureBox1.TabStop = False
        '
        'TrackFreq
        '
        Me.TrackFreq.LargeChange = 250
        Me.TrackFreq.Location = New System.Drawing.Point(16, 143)
        Me.TrackFreq.Maximum = 2500
        Me.TrackFreq.Minimum = 1
        Me.TrackFreq.Name = "TrackFreq"
        Me.TrackFreq.Size = New System.Drawing.Size(369, 45)
        Me.TrackFreq.SmallChange = 10
        Me.TrackFreq.TabIndex = 1
        Me.TrackFreq.TickFrequency = 100
        Me.TrackFreq.TickStyle = System.Windows.Forms.TickStyle.Both
        Me.TrackFreq.Value = 100
        '
        'cmdProgramFreq
        '
        Me.cmdProgramFreq.Font = New System.Drawing.Font("Microsoft Sans Serif", 9.75!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.cmdProgramFreq.Location = New System.Drawing.Point(139, 233)
        Me.cmdProgramFreq.Name = "cmdProgramFreq"
        Me.cmdProgramFreq.Size = New System.Drawing.Size(86, 30)
        Me.cmdProgramFreq.TabIndex = 3
        Me.cmdProgramFreq.Text = "Program"
        Me.cmdProgramFreq.UseVisualStyleBackColor = True
        '
        'lblHertz
        '
        Me.lblHertz.AutoSize = True
        Me.lblHertz.Font = New System.Drawing.Font("Microsoft Sans Serif", 12.0!, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.lblHertz.Location = New System.Drawing.Point(199, 198)
        Me.lblHertz.Name = "lblHertz"
        Me.lblHertz.Size = New System.Drawing.Size(130, 20)
        Me.lblHertz.TabIndex = 4
        Me.lblHertz.Text = "Hz (X.XX MHz)"
        '
        'txtFrequency
        '
        Me.txtFrequency.AllowNull = True
        Me.txtFrequency.Font = New System.Drawing.Font("Microsoft Sans Serif", 11.25!, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, CType(0, Byte))
        Me.txtFrequency.Location = New System.Drawing.Point(70, 194)
        Me.txtFrequency.MaxValue = CType(250000000UI, UInteger)
        Me.txtFrequency.MinValue = CType(100000UI, UInteger)
        Me.txtFrequency.Name = "txtFrequency"
        Me.txtFrequency.Size = New System.Drawing.Size(123, 24)
        Me.txtFrequency.TabIndex = 2
        Me.txtFrequency.TextAlign = System.Windows.Forms.HorizontalAlignment.Center
        '
        'Skyworks_Si514
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.Controls.Add(Me.lblHertz)
        Me.Controls.Add(Me.cmdProgramFreq)
        Me.Controls.Add(Me.txtFrequency)
        Me.Controls.Add(Me.TrackFreq)
        Me.Controls.Add(Me.PictureBox1)
        Me.Name = "Skyworks_Si514"
        Me.Size = New System.Drawing.Size(404, 273)
        CType(Me.PictureBox1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.TrackFreq, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents PictureBox1 As PictureBox
    Friend WithEvents TrackFreq As TrackBar
    Friend WithEvents txtFrequency As DoxBoxes.Uint32Box
    Friend WithEvents cmdProgramFreq As Button
    Friend WithEvents lblHertz As Label
End Class
