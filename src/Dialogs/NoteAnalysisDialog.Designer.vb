<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class NoteAnalysisDialog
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
        Me.Graph = New NoteGraphPanel()
        Me.HoverLabel = New System.Windows.Forms.Label()
        Me.StatsList = New System.Windows.Forms.ListView()
        Me.ColumnItem = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.ColumnValue = CType(New System.Windows.Forms.ColumnHeader(), System.Windows.Forms.ColumnHeader)
        Me.RefreshButton = New System.Windows.Forms.Button()
        Me.CloseDialogButton = New System.Windows.Forms.Button()
        Me.SuspendLayout()
        '
        'Graph
        '
        Me.Graph.BackColor = System.Drawing.Color.FromArgb(CType(CType(16, Byte), Integer), CType(CType(24, Byte), Integer), CType(CType(32, Byte), Integer))
        Me.Graph.Location = New System.Drawing.Point(10, 10)
        Me.Graph.Name = "Graph"
        Me.Graph.Size = New System.Drawing.Size(740, 240)
        Me.Graph.TabIndex = 0
        '
        'HoverLabel
        '
        Me.HoverLabel.Location = New System.Drawing.Point(10, 254)
        Me.HoverLabel.Name = "HoverLabel"
        Me.HoverLabel.Size = New System.Drawing.Size(740, 16)
        Me.HoverLabel.TabIndex = 1
        '
        'StatsList
        '
        Me.StatsList.Columns.AddRange(New System.Windows.Forms.ColumnHeader() {Me.ColumnItem, Me.ColumnValue})
        Me.StatsList.FullRowSelect = True
        Me.StatsList.Location = New System.Drawing.Point(10, 276)
        Me.StatsList.MultiSelect = False
        Me.StatsList.Name = "StatsList"
        Me.StatsList.Size = New System.Drawing.Size(740, 170)
        Me.StatsList.TabIndex = 2
        Me.StatsList.UseCompatibleStateImageBehavior = False
        Me.StatsList.View = System.Windows.Forms.View.Details
        '
        'ColumnItem
        '
        Me.ColumnItem.Text = "Item"
        Me.ColumnItem.Width = 220
        '
        'ColumnValue
        '
        Me.ColumnValue.Text = "Value"
        Me.ColumnValue.Width = 500
        '
        'RefreshButton
        '
        Me.RefreshButton.Location = New System.Drawing.Point(10, 456)
        Me.RefreshButton.Name = "RefreshButton"
        Me.RefreshButton.Size = New System.Drawing.Size(90, 23)
        Me.RefreshButton.TabIndex = 3
        Me.RefreshButton.Text = "Refresh"
        Me.RefreshButton.UseVisualStyleBackColor = True
        '
        'CloseDialogButton
        '
        Me.CloseDialogButton.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.CloseDialogButton.Location = New System.Drawing.Point(675, 456)
        Me.CloseDialogButton.Name = "CloseDialogButton"
        Me.CloseDialogButton.Size = New System.Drawing.Size(75, 23)
        Me.CloseDialogButton.TabIndex = 4
        Me.CloseDialogButton.Text = "Close"
        Me.CloseDialogButton.UseVisualStyleBackColor = True
        '
        'NoteAnalysisDialog
        '
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None
        Me.CancelButton = Me.CloseDialogButton
        Me.ClientSize = New System.Drawing.Size(760, 491)
        Me.Controls.Add(Me.Graph)
        Me.Controls.Add(Me.HoverLabel)
        Me.Controls.Add(Me.StatsList)
        Me.Controls.Add(Me.RefreshButton)
        Me.Controls.Add(Me.CloseDialogButton)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "NoteAnalysisDialog"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Chart Analysis"
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents Graph As NoteGraphPanel
    Friend WithEvents HoverLabel As System.Windows.Forms.Label
    Friend WithEvents StatsList As System.Windows.Forms.ListView
    Friend WithEvents ColumnItem As System.Windows.Forms.ColumnHeader
    Friend WithEvents ColumnValue As System.Windows.Forms.ColumnHeader
    Friend WithEvents RefreshButton As System.Windows.Forms.Button
    Friend WithEvents CloseDialogButton As System.Windows.Forms.Button
End Class
