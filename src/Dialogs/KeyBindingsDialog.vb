Imports System.Windows.Forms

''' <summary>メニューコマンドに割り当てるキーの一覧。</summary>
Public Class KeyBindingEntry
    Public Property Id As String
    Public Property DisplayText As String
    Public Property DefaultKeys As Keys
    Public Property CurrentKeys As Keys
    Public Property Item As ToolStripMenuItem
End Class

''' <summary>キー割り当ての変更ダイアログ。</summary>
Public Class KeyBindingsDialog
    Private ReadOnly Entries As List(Of KeyBindingEntry)
    Private ReadOnly Converter As New KeysConverter()
    Private Capturing As Boolean = False
    Private Japanese As Boolean

    Public Sub New(ByVal entries As List(Of KeyBindingEntry))
        InitializeComponent()
        Me.Entries = entries
        Japanese = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"

        Text = If(Japanese, "キー割り当て", "Key Bindings")
        FilterLabel.Text = If(Japanese, "絞り込み", "Filter")
        ColumnCommand.Text = If(Japanese, "コマンド", "Command")
        ColumnKey.Text = If(Japanese, "キー", "Key")
        ColumnDefault.Text = If(Japanese, "初期値", "Default")
        KeyLabel.Text = If(Japanese, "選択中のキー", "Key")
        AssignButton.Text = If(Japanese, "キーを割り当て", "Assign")
        ClearButton.Text = If(Japanese, "割り当て解除", "Clear")
        ResetButton.Text = If(Japanese, "初期値に戻す", "Default")
        OKDialogButton.Text = Strings.OK
        CancelDialogButton.Text = Strings.Cancel

        FillList()
    End Sub

    Private Function KeyText(ByVal xKeys As Keys) As String
        If xKeys = Keys.None Then Return ""
        Return Converter.ConvertToString(xKeys)
    End Function

    Private Sub FillList()
        Dim xSelectedId As String = Nothing
        If CommandList.SelectedItems.Count > 0 Then xSelectedId = DirectCast(CommandList.SelectedItems(0).Tag, KeyBindingEntry).Id

        Dim xFilter As String = FilterTextBox.Text.Trim()
        CommandList.BeginUpdate()
        CommandList.Items.Clear()
        For Each xEntry As KeyBindingEntry In Entries
            If xFilter <> "" AndAlso
               xEntry.DisplayText.IndexOf(xFilter, StringComparison.OrdinalIgnoreCase) < 0 AndAlso
               KeyText(xEntry.CurrentKeys).IndexOf(xFilter, StringComparison.OrdinalIgnoreCase) < 0 Then Continue For

            Dim xRow As New ListViewItem(xEntry.DisplayText)
            xRow.SubItems.Add(KeyText(xEntry.CurrentKeys))
            xRow.SubItems.Add(KeyText(xEntry.DefaultKeys))
            xRow.Tag = xEntry
            CommandList.Items.Add(xRow)
            If xEntry.Id = xSelectedId Then xRow.Selected = True
        Next
        CommandList.EndUpdate()
        UpdateKeyBox()
    End Sub

    Private Function SelectedEntry() As KeyBindingEntry
        If CommandList.SelectedItems.Count = 0 Then Return Nothing
        Return DirectCast(CommandList.SelectedItems(0).Tag, KeyBindingEntry)
    End Function

    Private Sub UpdateKeyBox()
        Dim xEntry As KeyBindingEntry = SelectedEntry()
        KeyTextBox.Text = If(xEntry Is Nothing, "", KeyText(xEntry.CurrentKeys))
        Dim xHas As Boolean = xEntry IsNot Nothing
        AssignButton.Enabled = xHas
        ClearButton.Enabled = xHas
        ResetButton.Enabled = xHas
    End Sub

    Private Sub StopCapturing()
        Capturing = False
        AssignButton.Text = If(Japanese, "キーを割り当て", "Assign")
        UpdateKeyBox()
    End Sub

    Private Sub FilterTextBox_TextChanged(ByVal sender As Object, ByVal e As EventArgs) Handles FilterTextBox.TextChanged
        FillList()
    End Sub

    Private Sub CommandList_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles CommandList.SelectedIndexChanged
        If Capturing Then StopCapturing() Else UpdateKeyBox()
    End Sub

    Private Sub AssignButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles AssignButton.Click
        If SelectedEntry() Is Nothing Then Return
        Capturing = True
        AssignButton.Text = If(Japanese, "割り当てたいキーを押す...", "Press a key...")
        KeyTextBox.Text = ""
        CommandList.Focus()
    End Sub

    Private Sub ClearButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles ClearButton.Click
        Dim xEntry As KeyBindingEntry = SelectedEntry()
        If xEntry Is Nothing Then Return
        xEntry.CurrentKeys = Keys.None
        Capturing = False
        FillList()
        StopCapturing()
    End Sub

    Private Sub ResetButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles ResetButton.Click
        Dim xEntry As KeyBindingEntry = SelectedEntry()
        If xEntry Is Nothing Then Return
        xEntry.CurrentKeys = xEntry.DefaultKeys
        Capturing = False
        FillList()
        StopCapturing()
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, ByVal keyData As Keys) As Boolean
        If Not Capturing Then Return MyBase.ProcessCmdKey(msg, keyData)

        Dim xCode As Keys = keyData And Keys.KeyCode
        Select Case xCode
            Case Keys.ControlKey, Keys.ShiftKey, Keys.Menu, Keys.None
                Return True ' 修飾キー単独では確定しない
            Case Keys.Escape
                If keyData = Keys.Escape Then
                    StopCapturing()
                    Return True
                End If
        End Select

        Dim xEntry As KeyBindingEntry = SelectedEntry()
        If xEntry Is Nothing Then
            StopCapturing()
            Return True
        End If

        ' すでに他のコマンドが使っていれば、そちらの割り当てを外す
        For Each xOther As KeyBindingEntry In Entries
            If xOther IsNot xEntry AndAlso xOther.CurrentKeys = keyData Then xOther.CurrentKeys = Keys.None
        Next

        xEntry.CurrentKeys = keyData
        FillList()
        StopCapturing()
        Return True
    End Function
End Class
