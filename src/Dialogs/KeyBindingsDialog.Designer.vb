<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class KeyBindingsDialog
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso components IsNot Nothing Then
            components.Dispose()
        End If
        MyBase.Dispose(disposing)
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.FilterLabel = New System.Windows.Forms.Label()
        Me.FilterTextBox = New System.Windows.Forms.TextBox()
        Me.CommandList = New System.Windows.Forms.ListView()
        Me.ColumnCommand = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ColumnKey = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ColumnDefault = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.KeyLabel = New System.Windows.Forms.Label()
        Me.KeyTextBox = New System.Windows.Forms.TextBox()
        Me.AssignButton = New System.Windows.Forms.Button()
        Me.ClearButton = New System.Windows.Forms.Button()
        Me.ResetButton = New System.Windows.Forms.Button()
        Me.OKDialogButton = New System.Windows.Forms.Button()
        Me.CancelDialogButton = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'FilterLabel
        '
        Me.FilterLabel.AutoSize = True
        Me.FilterLabel.Location = New System.Drawing.Point(12, 15)
        Me.FilterLabel.Name = "FilterLabel"
        Me.FilterLabel.Size = New System.Drawing.Size(29, 12)
        Me.FilterLabel.TabIndex = 0
        Me.FilterLabel.Text = "Filter"
        '
        'FilterTextBox
        '
        Me.FilterTextBox.Location = New System.Drawing.Point(80, 12)
        Me.FilterTextBox.Name = "FilterTextBox"
        Me.FilterTextBox.Size = New System.Drawing.Size(472, 19)
        Me.FilterTextBox.TabIndex = 1
        '
        'CommandList
        '
        Me.CommandList.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.ColumnCommand, Me.ColumnKey, Me.ColumnDefault})
        Me.CommandList.FullRowSelect = True
        Me.CommandList.HideSelection = False
        Me.CommandList.Location = New System.Drawing.Point(12, 40)
        Me.CommandList.MultiSelect = False
        Me.CommandList.Name = "CommandList"
        Me.CommandList.Size = New System.Drawing.Size(540, 300)
        Me.CommandList.TabIndex = 2
        Me.CommandList.UseCompatibleStateImageBehavior = False
        Me.CommandList.View = System.Windows.Forms.View.Details
        '
        'ColumnCommand
        '
        Me.ColumnCommand.Text = "Command"
        Me.ColumnCommand.Width = 280
        '
        'ColumnKey
        '
        Me.ColumnKey.Text = "Key"
        Me.ColumnKey.Width = 130
        '
        'ColumnDefault
        '
        Me.ColumnDefault.Text = "Default"
        Me.ColumnDefault.Width = 110
        '
        'KeyLabel
        '
        Me.KeyLabel.AutoSize = True
        Me.KeyLabel.Location = New System.Drawing.Point(12, 354)
        Me.KeyLabel.Name = "KeyLabel"
        Me.KeyLabel.Size = New System.Drawing.Size(24, 12)
        Me.KeyLabel.TabIndex = 3
        Me.KeyLabel.Text = "Key"
        '
        'KeyTextBox
        '
        Me.KeyTextBox.Location = New System.Drawing.Point(80, 351)
        Me.KeyTextBox.Name = "KeyTextBox"
        Me.KeyTextBox.ReadOnly = True
        Me.KeyTextBox.Size = New System.Drawing.Size(180, 19)
        Me.KeyTextBox.TabIndex = 4
        '
        'AssignButton
        '
        Me.AssignButton.Location = New System.Drawing.Point(268, 349)
        Me.AssignButton.Name = "AssignButton"
        Me.AssignButton.Size = New System.Drawing.Size(90, 23)
        Me.AssignButton.TabIndex = 5
        Me.AssignButton.Text = "Assign"
        Me.AssignButton.UseVisualStyleBackColor = True
        '
        'ClearButton
        '
        Me.ClearButton.Location = New System.Drawing.Point(364, 349)
        Me.ClearButton.Name = "ClearButton"
        Me.ClearButton.Size = New System.Drawing.Size(90, 23)
        Me.ClearButton.TabIndex = 6
        Me.ClearButton.Text = "Clear"
        Me.ClearButton.UseVisualStyleBackColor = True
        '
        'ResetButton
        '
        Me.ResetButton.Location = New System.Drawing.Point(460, 349)
        Me.ResetButton.Name = "ResetButton"
        Me.ResetButton.Size = New System.Drawing.Size(92, 23)
        Me.ResetButton.TabIndex = 7
        Me.ResetButton.Text = "Default"
        Me.ResetButton.UseVisualStyleBackColor = True
        '
        'OKDialogButton
        '
        Me.OKDialogButton.DialogResult = System.Windows.Forms.DialogResult.OK
        Me.OKDialogButton.Location = New System.Drawing.Point(396, 388)
        Me.OKDialogButton.Name = "OKDialogButton"
        Me.OKDialogButton.Size = New System.Drawing.Size(75, 23)
        Me.OKDialogButton.TabIndex = 8
        Me.OKDialogButton.Text = "OK"
        Me.OKDialogButton.UseVisualStyleBackColor = True
        '
        'CancelDialogButton
        '
        Me.CancelDialogButton.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.CancelDialogButton.Location = New System.Drawing.Point(477, 388)
        Me.CancelDialogButton.Name = "CancelDialogButton"
        Me.CancelDialogButton.Size = New System.Drawing.Size(75, 23)
        Me.CancelDialogButton.TabIndex = 9
        Me.CancelDialogButton.Text = "Cancel"
        Me.CancelDialogButton.UseVisualStyleBackColor = True
        '
        'KeyBindingsDialog
        '
        Me.AcceptButton = Me.OKDialogButton
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None
        Me.CancelButton = Me.CancelDialogButton
        Me.ClientSize = New System.Drawing.Size(564, 423)
        Me.Controls.Add(Me.FilterLabel)
        Me.Controls.Add(Me.FilterTextBox)
        Me.Controls.Add(Me.CommandList)
        Me.Controls.Add(Me.KeyLabel)
        Me.Controls.Add(Me.KeyTextBox)
        Me.Controls.Add(Me.AssignButton)
        Me.Controls.Add(Me.ClearButton)
        Me.Controls.Add(Me.ResetButton)
        Me.Controls.Add(Me.OKDialogButton)
        Me.Controls.Add(Me.CancelDialogButton)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "KeyBindingsDialog"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Key Bindings"
        Me.ResumeLayout(False)
        Me.PerformLayout()

    End Sub

    Friend WithEvents FilterLabel As System.Windows.Forms.Label
    Friend WithEvents FilterTextBox As System.Windows.Forms.TextBox
    Friend WithEvents CommandList As System.Windows.Forms.ListView
    Friend WithEvents ColumnCommand As System.Windows.Forms.ColumnHeader
    Friend WithEvents ColumnKey As System.Windows.Forms.ColumnHeader
    Friend WithEvents ColumnDefault As System.Windows.Forms.ColumnHeader
    Friend WithEvents KeyLabel As System.Windows.Forms.Label
    Friend WithEvents KeyTextBox As System.Windows.Forms.TextBox
    Friend WithEvents AssignButton As System.Windows.Forms.Button
    Friend WithEvents ClearButton As System.Windows.Forms.Button
    Friend WithEvents ResetButton As System.Windows.Forms.Button
    Friend WithEvents OKDialogButton As System.Windows.Forms.Button
    Friend WithEvents CancelDialogButton As System.Windows.Forms.Button
End Class
