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

        ' 他のコマンドとの競合、エディタ標準の操作との重複を警告する
        Dim xConflicts As New List(Of KeyBindingEntry)
        For Each xOther As KeyBindingEntry In Entries
            If xOther IsNot xEntry AndAlso xOther.CurrentKeys = keyData Then xConflicts.Add(xOther)
        Next

        Dim xReserved As String = ReservedKeyDescription(keyData)
        If xConflicts.Count > 0 OrElse xReserved <> "" Then
            Dim xMessage As New System.Text.StringBuilder()
            xMessage.AppendLine(If(Japanese,
                                   "「" & KeyText(keyData) & "」はすでに使われています。",
                                   """" & KeyText(keyData) & """ is already in use."))
            xMessage.AppendLine()
            For Each xOther As KeyBindingEntry In xConflicts
                xMessage.AppendLine(If(Japanese, "・割り当て済み: ", "- Assigned to: ") & xOther.DisplayText)
            Next
            If xReserved <> "" Then
                xMessage.AppendLine(If(Japanese, "・エディタ標準の操作: ", "- Built-in editor key: ") & xReserved)
            End If
            xMessage.AppendLine()
            xMessage.Append(If(Japanese,
                               "それでも割り当てますか?(割り当て済みのコマンドからは、このキーが外れます)",
                               "Assign it anyway? (It will be removed from the commands above.)"))

            Capturing = False
            Dim xAnswer As DialogResult = MessageBox.Show(Me, xMessage.ToString(), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            If xAnswer <> DialogResult.Yes Then
                StopCapturing()
                Return True
            End If
        End If

        For Each xOther As KeyBindingEntry In xConflicts
            xOther.CurrentKeys = Keys.None
        Next

        xEntry.CurrentKeys = keyData
        FillList()
        StopCapturing()
        Return True
    End Function

    ''' <summary>エディタ内で固定になっている操作と重なるキーなら、その説明を返す。</summary>
    Private Function ReservedKeyDescription(ByVal keyData As Keys) As String
        Dim xCode As Keys = keyData And Keys.KeyCode
        Dim xCtrl As Boolean = (keyData And Keys.Control) <> Keys.None
        Dim xShift As Boolean = (keyData And Keys.Shift) <> Keys.None
        Dim xAlt As Boolean = (keyData And Keys.Alt) <> Keys.None

        If xCtrl AndAlso Not xAlt Then
            Select Case xCode
                Case Keys.Z : Return If(xShift, "", If(Japanese, "元に戻す (Ctrl+Z)", "Undo (Ctrl+Z)"))
                Case Keys.Y : Return If(xShift, "", If(Japanese, "やり直し (Ctrl+Y)", "Redo (Ctrl+Y)"))
                Case Keys.X : Return If(Japanese, "切り取り (Ctrl+X)", "Cut (Ctrl+X)")
                Case Keys.C : Return If(Japanese, "コピー (Ctrl+C)", "Copy (Ctrl+C)")
                Case Keys.V : Return If(Japanese, "貼り付け (Ctrl+V)", "Paste (Ctrl+V)")
                Case Keys.A : Return If(Japanese, "すべて選択 (Ctrl+A)", "Select All (Ctrl+A)")
                Case Keys.F : Return If(Japanese, "検索 (Ctrl+F)", "Find (Ctrl+F)")
                Case Keys.T : Return If(Japanese, "統計 (Ctrl+T)", "Statistics (Ctrl+T)")
                Case Keys.Oemplus, Keys.Add : Return If(Japanese, "分割表示を追加 (Ctrl++)", "Add split view (Ctrl++)")
                Case Keys.OemMinus, Keys.Subtract : Return If(Japanese, "分割表示を削除 (Ctrl+-)", "Remove split view (Ctrl+-)")
                Case Keys.Oem5, Keys.Oem102 : Return If(Japanese, "分割表示のスクロール同期 (Ctrl+\)", "Sync split scroll (Ctrl+\)")
            End Select
        End If

        If Not xCtrl AndAlso Not xAlt Then
            Select Case xCode
                Case Keys.F11 : Return If(Japanese, "全画面 (F11)", "Full screen (F11)")
                Case Keys.G : Return If(Japanese, "グリッドスナップ切り替え (G)", "Toggle grid snap (G)")
                Case Keys.L : Return If(Japanese, "ロングノーツ入力 (L)", "Long note (L)")
                Case Keys.S : Return If(Japanese, "通常ノーツ入力 (S)", "Normal note (S)")
                Case Keys.M : Return If(Japanese, "ミラー (M)", "Mirror (M)")
                Case Keys.D : Return If(Japanese, "縦方向の固定 (D)", "Disable vertical move (D)")
                Case Keys.Tab : Return If(Japanese, "列グループの移動 (Tab)", "Move column group (Tab)")
                Case Keys.Up, Keys.Down, Keys.Left, Keys.Right : Return If(Japanese, "ノーツ移動・スクロール (矢印キー)", "Move notes / scroll (arrow keys)")
                Case Keys.Delete : Return If(Japanese, "ノーツ削除 (Delete)", "Delete notes (Delete)")
            End Select
        End If

        Return ""
    End Function
End Class
