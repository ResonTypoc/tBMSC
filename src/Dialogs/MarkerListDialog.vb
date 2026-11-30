Imports System.Windows.Forms

''' <summary>グリッドに置いたメモ(マーカー)の一覧。ジャンプ・メモの編集・削除ができる。</summary>
Public Class MarkerListDialog
    Private ReadOnly Markers As List(Of ChartMarker)
    Private ReadOnly PositionText As Func(Of ChartMarker, String)
    Private Japanese As Boolean

    ''' <summary>一覧を変更した(メモの編集・削除)か。</summary>
    Public Property Changed As Boolean = False

    ''' <summary>「ジャンプ」で選んだマーカー。選んでいなければ Nothing。</summary>
    Public Property JumpTarget As ChartMarker = Nothing

    Public Sub New(ByVal markers As List(Of ChartMarker), ByVal positionText As Func(Of ChartMarker, String))
        InitializeComponent()
        Me.Markers = markers
        Me.PositionText = positionText
        Japanese = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"

        Text = If(Japanese, "マーカー一覧", "Markers")
        ColumnPosition.Text = If(Japanese, "位置", "Position")
        ColumnMemo.Text = If(Japanese, "メモ", "Memo")
        JumpButton.Text = If(Japanese, "ジャンプ", "Jump")
        EditButton.Text = If(Japanese, "メモを編集...", "Edit...")
        DeleteButton.Text = If(Japanese, "削除", "Delete")
        CloseDialogButton.Text = If(Japanese, "閉じる", "Close")

        FillList(Nothing)
    End Sub

    Private Sub FillList(ByVal xSelect As ChartMarker)
        MarkerList.BeginUpdate()
        MarkerList.Items.Clear()
        For Each xMarker As ChartMarker In Markers
            Dim xRow As New ListViewItem(PositionText(xMarker))
            xRow.SubItems.Add(xMarker.Text)
            xRow.ForeColor = xMarker.Color
            xRow.Tag = xMarker
            MarkerList.Items.Add(xRow)
            If xMarker Is xSelect Then xRow.Selected = True
        Next
        MarkerList.EndUpdate()
        UpdateButtons()
    End Sub

    Private Function SelectedMarker() As ChartMarker
        If MarkerList.SelectedItems.Count = 0 Then Return Nothing
        Return DirectCast(MarkerList.SelectedItems(0).Tag, ChartMarker)
    End Function

    Private Sub UpdateButtons()
        Dim xHas As Boolean = SelectedMarker() IsNot Nothing
        JumpButton.Enabled = xHas
        EditButton.Enabled = xHas
        DeleteButton.Enabled = xHas
    End Sub

    Private Sub MarkerList_SelectedIndexChanged(ByVal sender As Object, ByVal e As EventArgs) Handles MarkerList.SelectedIndexChanged
        UpdateButtons()
    End Sub

    Private Sub MarkerList_DoubleClick(ByVal sender As Object, ByVal e As EventArgs) Handles MarkerList.DoubleClick
        JumpButton.PerformClick()
    End Sub

    Private Sub JumpButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles JumpButton.Click
        JumpTarget = SelectedMarker()
        If JumpTarget IsNot Nothing Then DialogResult = DialogResult.OK
    End Sub

    Private Sub EditButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles EditButton.Click
        Dim xMarker As ChartMarker = SelectedMarker()
        If xMarker Is Nothing Then Return

        Using xDialog As New TextInputDialog(If(Japanese, "メモ", "Memo"), Text, xMarker.Text)
            If xDialog.ShowDialog(Me) <> DialogResult.OK Then Return

            Dim xText As String = ChartMarker.CleanText(xDialog.InputText)
            If xText = "" Then Return
            xMarker.Text = xText
        End Using

        Changed = True
        FillList(xMarker)
    End Sub

    Private Sub DeleteButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles DeleteButton.Click
        Dim xMarker As ChartMarker = SelectedMarker()
        If xMarker Is Nothing Then Return

        Dim xMessage As String = If(Japanese, "このマーカーを削除しますか?" & vbCrLf & xMarker.Text, "Delete this marker?" & vbCrLf & xMarker.Text)
        If MessageBox.Show(Me, xMessage, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Markers.Remove(xMarker)
        Changed = True
        FillList(Nothing)
    End Sub
End Class
