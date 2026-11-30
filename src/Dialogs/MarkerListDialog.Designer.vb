<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class MarkerListDialog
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
        Me.MarkerList = New System.Windows.Forms.ListView()
        Me.ColumnPosition = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ColumnMemo = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.JumpButton = New System.Windows.Forms.Button()
        Me.EditButton = New System.Windows.Forms.Button()
        Me.DeleteButton = New System.Windows.Forms.Button()
        Me.CloseDialogButton = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'MarkerList
        '
        Me.MarkerList.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.ColumnPosition, Me.ColumnMemo})
        Me.MarkerList.FullRowSelect = True
        Me.MarkerList.HideSelection = False
        Me.MarkerList.Location = New System.Drawing.Point(12, 12)
        Me.MarkerList.MultiSelect = False
        Me.MarkerList.Name = "MarkerList"
        Me.MarkerList.Size = New System.Drawing.Size(460, 280)
        Me.MarkerList.TabIndex = 0
        Me.MarkerList.UseCompatibleStateImageBehavior = False
        Me.MarkerList.View = System.Windows.Forms.View.Details
        '
        'ColumnPosition
        '
        Me.ColumnPosition.Text = "Position"
        Me.ColumnPosition.Width = 110
        '
        'ColumnMemo
        '
        Me.ColumnMemo.Text = "Memo"
        Me.ColumnMemo.Width = 330
        '
        'JumpButton
        '
        Me.JumpButton.Location = New System.Drawing.Point(12, 302)
        Me.JumpButton.Name = "JumpButton"
        Me.JumpButton.Size = New System.Drawing.Size(90, 23)
        Me.JumpButton.TabIndex = 1
        Me.JumpButton.Text = "Jump"
        Me.JumpButton.UseVisualStyleBackColor = True
        '
        'EditButton
        '
        Me.EditButton.Location = New System.Drawing.Point(108, 302)
        Me.EditButton.Name = "EditButton"
        Me.EditButton.Size = New System.Drawing.Size(90, 23)
        Me.EditButton.TabIndex = 2
        Me.EditButton.Text = "Edit"
        Me.EditButton.UseVisualStyleBackColor = True
        '
        'DeleteButton
        '
        Me.DeleteButton.Location = New System.Drawing.Point(204, 302)
        Me.DeleteButton.Name = "DeleteButton"
        Me.DeleteButton.Size = New System.Drawing.Size(90, 23)
        Me.DeleteButton.TabIndex = 3
        Me.DeleteButton.Text = "Delete"
        Me.DeleteButton.UseVisualStyleBackColor = True
        '
        'CloseDialogButton
        '
        Me.CloseDialogButton.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.CloseDialogButton.Location = New System.Drawing.Point(397, 302)
        Me.CloseDialogButton.Name = "CloseDialogButton"
        Me.CloseDialogButton.Size = New System.Drawing.Size(75, 23)
        Me.CloseDialogButton.TabIndex = 4
        Me.CloseDialogButton.Text = "Close"
        Me.CloseDialogButton.UseVisualStyleBackColor = True
        '
        'MarkerListDialog
        '
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None
        Me.CancelButton = Me.CloseDialogButton
        Me.ClientSize = New System.Drawing.Size(484, 337)
        Me.Controls.Add(Me.MarkerList)
        Me.Controls.Add(Me.JumpButton)
        Me.Controls.Add(Me.EditButton)
        Me.Controls.Add(Me.DeleteButton)
        Me.Controls.Add(Me.CloseDialogButton)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "MarkerListDialog"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Markers"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents MarkerList As System.Windows.Forms.ListView
    Friend WithEvents ColumnPosition As System.Windows.Forms.ColumnHeader
    Friend WithEvents ColumnMemo As System.Windows.Forms.ColumnHeader
    Friend WithEvents JumpButton As System.Windows.Forms.Button
    Friend WithEvents EditButton As System.Windows.Forms.Button
    Friend WithEvents DeleteButton As System.Windows.Forms.Button
    Friend WithEvents CloseDialogButton As System.Windows.Forms.Button
End Class
