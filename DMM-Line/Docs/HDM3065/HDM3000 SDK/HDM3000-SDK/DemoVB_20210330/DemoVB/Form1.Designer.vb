<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Main
    Inherits System.Windows.Forms.Form

    'Form 重写 Dispose，以清理组件列表。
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

    'Windows 窗体设计器所必需的
    Private components As System.ComponentModel.IContainer

    '注意: 以下过程是 Windows 窗体设计器所必需的
    '可以使用 Windows 窗体设计器修改它。  
    '不要使用代码编辑器修改它。
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.Label1 = New System.Windows.Forms.Label()
        Me.InstrAddr = New System.Windows.Forms.TextBox()
        Me.Connect = New System.Windows.Forms.Button()
        Me.Label2 = New System.Windows.Forms.Label()
        Me.TxtCommand = New System.Windows.Forms.TextBox()
        Me.Label3 = New System.Windows.Forms.Label()
        Me.TxtResponse = New System.Windows.Forms.TextBox()
        Me.BtnSendCommand = New System.Windows.Forms.Button()
        Me.BtnReadResponse = New System.Windows.Forms.Button()
        Me.BtnSendAndRead = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'Label1
        '
        Me.Label1.AutoSize = True
        Me.Label1.Location = New System.Drawing.Point(15, 26)
        Me.Label1.Name = "Label1"
        Me.Label1.Size = New System.Drawing.Size(113, 12)
        Me.Label1.TabIndex = 0
        Me.Label1.Text = "Instrument Address"
        '
        'InstrAddr
        '
        Me.InstrAddr.Location = New System.Drawing.Point(154, 22)
        Me.InstrAddr.Name = "InstrAddr"
        Me.InstrAddr.Size = New System.Drawing.Size(369, 21)
        Me.InstrAddr.TabIndex = 1
        '
        'Connect
        '
        Me.Connect.Location = New System.Drawing.Point(528, 20)
        Me.Connect.Name = "Connect"
        Me.Connect.Size = New System.Drawing.Size(79, 24)
        Me.Connect.TabIndex = 2
        Me.Connect.Text = "Connect"
        Me.Connect.UseVisualStyleBackColor = True
        '
        'Label2
        '
        Me.Label2.AutoSize = True
        Me.Label2.Location = New System.Drawing.Point(15, 78)
        Me.Label2.Name = "Label2"
        Me.Label2.Size = New System.Drawing.Size(47, 12)
        Me.Label2.TabIndex = 3
        Me.Label2.Text = "Command"
        '
        'TxtCommand
        '
        Me.TxtCommand.Location = New System.Drawing.Point(154, 75)
        Me.TxtCommand.Name = "TxtCommand"
        Me.TxtCommand.Size = New System.Drawing.Size(447, 21)
        Me.TxtCommand.TabIndex = 4
        '
        'Label3
        '
        Me.Label3.AutoSize = True
        Me.Label3.Location = New System.Drawing.Point(15, 162)
        Me.Label3.Name = "Label3"
        Me.Label3.Size = New System.Drawing.Size(53, 12)
        Me.Label3.TabIndex = 5
        Me.Label3.Text = "Response"
        '
        'TxtResponse
        '
        Me.TxtResponse.Location = New System.Drawing.Point(12, 180)
        Me.TxtResponse.Multiline = True
        Me.TxtResponse.Name = "TxtResponse"
        Me.TxtResponse.ReadOnly = True
        Me.TxtResponse.Size = New System.Drawing.Size(589, 139)
        Me.TxtResponse.TabIndex = 6
        '
        'BtnSendCommand
        '
        Me.BtnSendCommand.Location = New System.Drawing.Point(154, 116)
        Me.BtnSendCommand.Name = "BtnSendCommand"
        Me.BtnSendCommand.Size = New System.Drawing.Size(96, 27)
        Me.BtnSendCommand.TabIndex = 7
        Me.BtnSendCommand.Text = "Send Command"
        Me.BtnSendCommand.UseVisualStyleBackColor = True
        '
        'BtnReadResponse
        '
        Me.BtnReadResponse.Location = New System.Drawing.Point(267, 116)
        Me.BtnReadResponse.Name = "BtnReadResponse"
        Me.BtnReadResponse.Size = New System.Drawing.Size(96, 27)
        Me.BtnReadResponse.TabIndex = 8
        Me.BtnReadResponse.Text = "Read Response"
        Me.BtnReadResponse.UseVisualStyleBackColor = True
        '
        'BtnSendAndRead
        '
        Me.BtnSendAndRead.Location = New System.Drawing.Point(380, 116)
        Me.BtnSendAndRead.Name = "BtnSendAndRead"
        Me.BtnSendAndRead.Size = New System.Drawing.Size(96, 27)
        Me.BtnSendAndRead.TabIndex = 9
        Me.BtnSendAndRead.Text = "Send && Read"
        Me.BtnSendAndRead.UseVisualStyleBackColor = True
        '
        'Main
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 12.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(613, 331)
        Me.Controls.Add(Me.BtnSendAndRead)
        Me.Controls.Add(Me.BtnReadResponse)
        Me.Controls.Add(Me.BtnSendCommand)
        Me.Controls.Add(Me.TxtResponse)
        Me.Controls.Add(Me.Label3)
        Me.Controls.Add(Me.TxtCommand)
        Me.Controls.Add(Me.Label2)
        Me.Controls.Add(Me.Connect)
        Me.Controls.Add(Me.InstrAddr)
        Me.Controls.Add(Me.Label1)
        Me.Name = "Main"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen
        Me.Text = "DemoVB"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents Label1 As Label
    Friend WithEvents InstrAddr As TextBox
    Friend WithEvents Connect As Button
    Friend WithEvents Label2 As Label
    Friend WithEvents TxtCommand As TextBox
    Friend WithEvents Label3 As Label
    Friend WithEvents TxtResponse As TextBox
    Friend WithEvents BtnSendCommand As Button
    Friend WithEvents BtnReadResponse As Button
    Friend WithEvents BtnSendAndRead As Button
End Class
