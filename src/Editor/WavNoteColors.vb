Imports System.IO
Imports System.Globalization
Imports nBMSC.Editor

''' <summary>
''' WAV番号ごとのノーツ色上書き。譜面ファイルと同じ場所の「譜面名.colors」に保存する(BMS本体は変更しない)。
''' </summary>
Partial Public Class MainWindow

    ''' <summary>WAV番号(1-1295) → ノーツの基準色。</summary>
    Private ReadOnly WavNoteColors As New Dictionary(Of Integer, Color)

    Private Function WavNoteColorFilePath(ByVal chartPath As String) As String
        If chartPath = "" OrElse Not Path.IsPathRooted(chartPath) Then Return ""
        Return chartPath & ".colors"
    End Function

    Private Sub LoadWavNoteColors(ByVal chartPath As String)
        WavNoteColors.Clear()

        Try
            Dim xPath As String = WavNoteColorFilePath(chartPath)
            If xPath = "" OrElse Not File.Exists(xPath) Then Return

            For Each xLine As String In File.ReadAllLines(xPath)
                Dim xParts() As String = xLine.Trim().Split(New Char() {" "c, ControlChars.Tab}, StringSplitOptions.RemoveEmptyEntries)
                If xParts.Length <> 2 Then Continue For

                Dim xWav As Integer
                Dim xRgb As Integer
                If Not Integer.TryParse(xParts(0), NumberStyles.Integer, CultureInfo.InvariantCulture, xWav) Then Continue For
                If Not Integer.TryParse(xParts(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, xRgb) Then Continue For
                If xWav < 1 OrElse xWav > 1295 Then Continue For

                WavNoteColors(xWav) = Color.FromArgb(255, Color.FromArgb(xRgb))
            Next
        Catch
            ' 読み込めなければ色指定なしとして扱う
        End Try
    End Sub

    Private Sub SaveWavNoteColors()
        Try
            Dim xPath As String = WavNoteColorFilePath(FileName)
            If xPath = "" Then Return

            If WavNoteColors.Count = 0 Then
                If File.Exists(xPath) Then File.Delete(xPath)
                Return
            End If

            Dim xLines As New List(Of String)
            Dim xKeys As New List(Of Integer)(WavNoteColors.Keys)
            xKeys.Sort()
            For Each xKey As Integer In xKeys
                Dim xRgb As Integer = WavNoteColors(xKey).ToArgb() And &HFFFFFF
                xLines.Add(xKey.ToString(CultureInfo.InvariantCulture) & " " &
                           xRgb.ToString("X6", CultureInfo.InvariantCulture))
            Next
            File.WriteAllLines(xPath, xLines)
        Catch
            ' 保存失敗でも編集は続行できるようにする
        End Try
    End Sub

    ''' <summary>色指定があれば上書きして True を返す。</summary>
    Private Function TryApplyWavNoteColor(ByVal sNote As Note, ByRef bright As Color, ByRef dark As Color) As Boolean
        If WavNoteColors.Count = 0 Then Return False
        If sNote.Landmine OrElse Not IsColumnSound(sNote.ColumnIndex) Then Return False

        Dim xColor As Color
        If Not WavNoteColors.TryGetValue(CInt(sNote.Value \ 10000), xColor) Then Return False

        bright = Color.FromArgb(bright.A, xColor)
        dark = Color.FromArgb(dark.A, Math.Max(0, CInt(xColor.R * 0.6)), Math.Max(0, CInt(xColor.G * 0.6)), Math.Max(0, CInt(xColor.B * 0.6)))
        Return True
    End Function

    Private Sub ChooseWavNoteColor()
        If LWAV.SelectedIndices.Count = 0 Then Return

        Dim xFirst As Integer = LWAV.SelectedIndices(0) + 1
        Dim xOrig As Color = Color.Purple
        WavNoteColors.TryGetValue(xFirst, xOrig)

        Dim xPicker As New ColorPicker
        xPicker.SetOrigColor(xOrig)
        If xPicker.ShowDialog(Me) = DialogResult.Cancel Then Return

        For Each xIndex As Integer In LWAV.SelectedIndices
            WavNoteColors(xIndex + 1) = Color.FromArgb(255, xPicker.NewColor)
        Next

        SaveWavNoteColors()
        RefreshPanelAll()
    End Sub

    Private Sub ResetWavNoteColor()
        Dim xChanged As Boolean = False
        For Each xIndex As Integer In LWAV.SelectedIndices
            If WavNoteColors.Remove(xIndex + 1) Then xChanged = True
        Next

        If Not xChanged Then Return
        SaveWavNoteColors()
        RefreshPanelAll()
    End Sub

    Private Sub DefinitionContextSetNoteColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ChooseWavNoteColor()
    End Sub

    Private Sub DefinitionContextResetNoteColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ResetWavNoteColor()
    End Sub

End Class
