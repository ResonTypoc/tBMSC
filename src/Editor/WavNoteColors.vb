Imports System.IO
Imports System.Globalization
Imports nBMSC.Editor

''' <summary>
''' 譜面ごとの見た目の追加設定。譜面ファイルと同じ場所の「譜面名.tbmsc」に保存する(BMS本体は変更しない)。
'''   wav 5 FF00FF      … WAV番号5のノーツ色
'''   col 100 Kick      … 列(列番号100)の表示名
''' 旧形式の「譜面名.colors」(「5 FF00FF」の行)も読み込める。
''' </summary>
Partial Public Class MainWindow

    ''' <summary>WAV番号(1-1295) → ノーツの基準色。</summary>
    Private ReadOnly WavNoteColors As New Dictionary(Of Integer, Color)

    ''' <summary>列番号 → 列名(B1などの下に表示する名前)。</summary>
    Private ReadOnly ColumnNames As New Dictionary(Of Integer, String)

    ''' <summary>#WAVごとのノーツ色をエディタに表示するか(ツールバーで切り替え)。</summary>
    Private ShowWavNoteColors As Boolean = True

    Private Function ChartExtraFilePath(ByVal chartPath As String) As String
        If chartPath = "" OrElse Not Path.IsPathRooted(chartPath) Then Return ""
        Return chartPath & ".tbmsc"
    End Function

    ''' <summary>グループ名 → グループの色。</summary>
    Private ReadOnly GroupColors As New Dictionary(Of String, Color)(StringComparer.OrdinalIgnoreCase)

    ''' <summary>WAV番号 → 所属するグループ名。</summary>
    Private ReadOnly WavGroups As New Dictionary(Of Integer, String)

    Private Sub ClearChartDecorations()
        WavNoteColors.Clear()
        ColumnNames.Clear()
        GroupColors.Clear()
        WavGroups.Clear()
        MutedColumns.Clear()
        SoloColumns.Clear()
        Markers.Clear()
        MarkerDragIndex = -1
        LWAV.Invalidate()
    End Sub

    ''' <summary>個別指定の色、なければグループの色を返す。</summary>
    Private Function TryGetWavColor(ByVal xWav As Integer, ByRef xColor As Color) As Boolean
        If WavNoteColors.TryGetValue(xWav, xColor) Then Return True

        Dim xGroup As String = Nothing
        If WavGroups.TryGetValue(xWav, xGroup) AndAlso GroupColors.TryGetValue(xGroup, xColor) Then Return True
        Return False
    End Function

    Private Sub LoadWavNoteColors(ByVal chartPath As String)
        ClearChartDecorations()

        Try
            Dim xPath As String = ChartExtraFilePath(chartPath)
            If xPath = "" Then Return

            Dim xLegacy As Boolean = False
            If Not File.Exists(xPath) Then
                xPath = chartPath & ".colors"
                xLegacy = True
                If Not File.Exists(xPath) Then Return
            End If

            For Each xLine As String In File.ReadAllLines(xPath)
                Dim xText As String = xLine.Trim()
                If xText = "" Then Continue For

                Dim xParts() As String = xText.Split(New Char() {" "c, ControlChars.Tab}, 3, StringSplitOptions.RemoveEmptyEntries)
                If xText.StartsWith("marker ", StringComparison.Ordinal) Then
                    ReadMarkerLine(xText)
                ElseIf xLegacy AndAlso xParts.Length = 2 Then
                    ReadWavColorLine(xParts(0), xParts(1))
                ElseIf xParts.Length = 2 AndAlso (xParts(0) = "mute" OrElse xParts(0) = "solo") Then
                    Dim xCol As Integer
                    If Integer.TryParse(xParts(1), NumberStyles.Integer, CultureInfo.InvariantCulture, xCol) Then
                        If xParts(0) = "mute" Then MutedColumns.Add(xCol) Else SoloColumns.Add(xCol)
                    End If
                ElseIf xParts.Length >= 3 AndAlso xParts(0) = "groupcolor" Then
                    Dim xRgb As Integer
                    If Integer.TryParse(xParts(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, xRgb) Then
                        GroupColors(xParts(2)) = Color.FromArgb(255, Color.FromArgb(xRgb))
                    End If
                ElseIf xParts.Length >= 3 AndAlso xParts(0) = "groupwav" Then
                    Dim xGroupWav As Integer
                    If Integer.TryParse(xParts(1), NumberStyles.Integer, CultureInfo.InvariantCulture, xGroupWav) Then
                        WavGroups(xGroupWav) = xParts(2)
                    End If
                ElseIf xParts.Length >= 3 AndAlso xParts(0) = "wav" Then
                    ReadWavColorLine(xParts(1), xParts(2))
                ElseIf xParts.Length >= 3 AndAlso xParts(0) = "col" Then
                    Dim xColumn As Integer
                    If Integer.TryParse(xParts(1), NumberStyles.Integer, CultureInfo.InvariantCulture, xColumn) Then
                        ColumnNames(xColumn) = xParts(2)
                    End If
                End If
            Next
        Catch
            ' 読み込めなければ設定なしとして扱う
        End Try

        LWAV.Invalidate()
    End Sub

    Private Sub ReadMarkerLine(ByVal xLine As String)
        Dim xParts() As String = xLine.Split(New Char() {" "c}, 5, StringSplitOptions.None)
        If xParts.Length < 5 Then Return

        Dim xMeasure As Integer
        Dim xRatio As Double
        Dim xRgb As Integer
        If Not Integer.TryParse(xParts(1), NumberStyles.Integer, CultureInfo.InvariantCulture, xMeasure) Then Return
        If Not Double.TryParse(xParts(2), NumberStyles.Float, CultureInfo.InvariantCulture, xRatio) Then Return
        If Not Integer.TryParse(xParts(3), NumberStyles.HexNumber, CultureInfo.InvariantCulture, xRgb) Then Return
        If xMeasure < 0 OrElse xMeasure > 999 OrElse xRatio < 0.0R Then Return

        Markers.Add(New ChartMarker With {
            .Measure = xMeasure,
            .Ratio = xRatio,
            .Color = Color.FromArgb(255, Color.FromArgb(xRgb)),
            .Text = ChartMarker.CleanText(xParts(4))})
    End Sub

    Private Sub ReadWavColorLine(ByVal xWavText As String, ByVal xRgbText As String)
        Dim xWav As Integer
        Dim xRgb As Integer
        If Not Integer.TryParse(xWavText, NumberStyles.Integer, CultureInfo.InvariantCulture, xWav) Then Return
        If Not Integer.TryParse(xRgbText.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, xRgb) Then Return
        If xWav < 1 OrElse xWav > 1295 Then Return

        WavNoteColors(xWav) = Color.FromArgb(255, Color.FromArgb(xRgb))
    End Sub

    Private Sub SaveWavNoteColors()
        Try
            Dim xPath As String = ChartExtraFilePath(FileName)
            If xPath = "" Then Return

            If WavNoteColors.Count = 0 AndAlso ColumnNames.Count = 0 AndAlso GroupColors.Count = 0 AndAlso
               WavGroups.Count = 0 AndAlso MutedColumns.Count = 0 AndAlso SoloColumns.Count = 0 AndAlso Markers.Count = 0 Then
                If File.Exists(xPath) Then File.Delete(xPath)
                Return
            End If

            Dim xLines As New List(Of String)

            Dim xWavKeys As New List(Of Integer)(WavNoteColors.Keys)
            xWavKeys.Sort()
            For Each xKey As Integer In xWavKeys
                Dim xRgb As Integer = WavNoteColors(xKey).ToArgb() And &HFFFFFF
                xLines.Add("wav " & xKey.ToString(CultureInfo.InvariantCulture) & " " &
                           xRgb.ToString("X6", CultureInfo.InvariantCulture))
            Next

            Dim xColKeys As New List(Of Integer)(ColumnNames.Keys)
            xColKeys.Sort()
            For Each xKey As Integer In xColKeys
                xLines.Add("col " & xKey.ToString(CultureInfo.InvariantCulture) & " " & ColumnNames(xKey))
            Next

            For Each xPair As KeyValuePair(Of String, Color) In GroupColors
                xLines.Add("groupcolor " & (xPair.Value.ToArgb() And &HFFFFFF).ToString("X6", CultureInfo.InvariantCulture) & " " & xPair.Key)
            Next

            Dim xGroupWavKeys As New List(Of Integer)(WavGroups.Keys)
            xGroupWavKeys.Sort()
            For Each xKey As Integer In xGroupWavKeys
                xLines.Add("groupwav " & xKey.ToString(CultureInfo.InvariantCulture) & " " & WavGroups(xKey))
            Next

            Dim xMuted As New List(Of Integer)(MutedColumns)
            xMuted.Sort()
            For Each xKey As Integer In xMuted
                xLines.Add("mute " & xKey.ToString(CultureInfo.InvariantCulture))
            Next

            Dim xSolo As New List(Of Integer)(SoloColumns)
            xSolo.Sort()
            For Each xKey As Integer In xSolo
                xLines.Add("solo " & xKey.ToString(CultureInfo.InvariantCulture))
            Next

            For Each xMarker As ChartMarker In Markers
                Dim xRgb As Integer = xMarker.Color.ToArgb() And &HFFFFFF
                xLines.Add("marker " & xMarker.Measure.ToString(CultureInfo.InvariantCulture) & " " &
                           xMarker.Ratio.ToString("R", CultureInfo.InvariantCulture) & " " &
                           xRgb.ToString("X6", CultureInfo.InvariantCulture) & " " & xMarker.Text)
            Next

            File.WriteAllLines(xPath, xLines)
        Catch
            ' 保存失敗でも編集は続行できるようにする
        End Try
    End Sub

    ''' <summary>色指定があれば上書きして True を返す。</summary>
    Private Function TryApplyWavNoteColor(ByVal sNote As Note, ByRef bright As Color, ByRef dark As Color) As Boolean
        If Not ShowWavNoteColors OrElse (WavNoteColors.Count = 0 AndAlso WavGroups.Count = 0) Then Return False
        If sNote.Landmine OrElse Not IsColumnSound(sNote.ColumnIndex) Then Return False

        Dim xColor As Color
        If Not TryGetWavColor(CInt(sNote.Value \ 10000), xColor) Then Return False

        bright = Color.FromArgb(bright.A, xColor)
        dark = Color.FromArgb(dark.A, Math.Max(0, CInt(xColor.R * 0.6)), Math.Max(0, CInt(xColor.G * 0.6)), Math.Max(0, CInt(xColor.B * 0.6)))
        Return True
    End Function

    ''' <summary>標準の色選択ダイアログに、固定のパレット(ユーザーが変えた分も保存)を表示して色を選ぶ。</summary>
    Private Function PickNoteColor(ByVal xOrig As Color, ByRef xResult As Color) As Boolean
        Using xDialog As New ColorDialog()
            xDialog.AllowFullOpen = True
            xDialog.FullOpen = True
            xDialog.AnyColor = True
            xDialog.CustomColors = LoadNotePalette()
            xDialog.Color = xOrig

            If xDialog.ShowDialog(Me) <> DialogResult.OK Then Return False

            SaveNotePalette(xDialog.CustomColors)
            xResult = Color.FromArgb(255, xDialog.Color)
            Return True
        End Using
    End Function

    Private Sub ChooseWavNoteColor()
        If LWAV.SelectedIndices.Count = 0 Then Return

        Dim xFirst As Integer = LWAV.SelectedIndices(0) + 1
        Dim xOrig As Color = Color.FromArgb(160, 32, 240)
        TryGetWavColor(xFirst, xOrig)

        Dim xPicked As Color
        If Not PickNoteColor(xOrig, xPicked) Then Return

        For Each xIndex As Integer In LWAV.SelectedIndices
            WavNoteColors(xIndex + 1) = xPicked
        Next

        SaveWavNoteColors()
        LWAV.Invalidate()
        RefreshPanelAll()
    End Sub

    Private Sub ResetWavNoteColor()
        Dim xChanged As Boolean = False
        For Each xIndex As Integer In LWAV.SelectedIndices
            If WavNoteColors.Remove(xIndex + 1) Then xChanged = True
            If WavGroups.Remove(xIndex + 1) Then xChanged = True
        Next

        If Not xChanged Then Return
        PruneEmptyGroups()
        SaveWavNoteColors()
        LWAV.Invalidate()
        RefreshPanelAll()
    End Sub

#Region "Color groups"

    Private Sub PruneEmptyGroups()
        Dim xUsed As New HashSet(Of String)(WavGroups.Values, StringComparer.OrdinalIgnoreCase)
        Dim xRemove As New List(Of String)
        For Each xName As String In GroupColors.Keys
            If Not xUsed.Contains(xName) Then xRemove.Add(xName)
        Next
        For Each xName As String In xRemove
            GroupColors.Remove(xName)
        Next
    End Sub

    Private Function SelectedWavGroupName() As String
        If LWAV.SelectedIndices.Count = 0 Then Return ""
        Dim xName As String = Nothing
        If WavGroups.TryGetValue(LWAV.SelectedIndices(0) + 1, xName) Then Return xName
        Return ""
    End Function

    ''' <summary>選択中のWAVをグループに登録する。新しい名前なら色も選ぶ。</summary>
    Private Sub AssignWavGroup()
        If LWAV.SelectedIndices.Count = 0 Then Return

        Dim xJa As Boolean = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"
        Dim xExisting As String = If(GroupColors.Count = 0, "", String.Join(", ", GroupColors.Keys))
        Dim xPrompt As String = If(xJa,
                                   "グループ名を入力してください。既存の名前なら、そのグループに追加します。" &
                                   If(xExisting = "", "", vbCrLf & "既存: " & xExisting),
                                   "Enter a group name. An existing name adds to that group." &
                                   If(xExisting = "", "", vbCrLf & "Existing: " & xExisting))
        Dim xName As String = ShowTextInput(xPrompt, If(xJa, "ノーツ色のグループ", "Note Color Group"), SelectedWavGroupName()).Trim()
        If xName = "" Then Return

        If Not GroupColors.ContainsKey(xName) Then
            Dim xPicked As Color
            If Not PickNoteColor(Color.FromArgb(160, 32, 240), xPicked) Then Return
            GroupColors(xName) = xPicked
        End If

        For Each xIndex As Integer In LWAV.SelectedIndices
            WavGroups(xIndex + 1) = xName
            WavNoteColors.Remove(xIndex + 1) ' 個別指定を外して、グループの色を使う
        Next

        PruneEmptyGroups()
        SaveWavNoteColors()
        LWAV.Invalidate()
        RefreshPanelAll()
    End Sub

    ''' <summary>選択中のWAVが属するグループの色を変える(メンバー全員に反映)。</summary>
    Private Sub ChangeWavGroupColor()
        Dim xName As String = SelectedWavGroupName()
        If xName = "" OrElse Not GroupColors.ContainsKey(xName) Then Return

        Dim xPicked As Color
        If Not PickNoteColor(GroupColors(xName), xPicked) Then Return

        GroupColors(xName) = xPicked
        SaveWavNoteColors()
        LWAV.Invalidate()
        RefreshPanelAll()
    End Sub

    Private Sub DefinitionContextGroupAssign_Click(ByVal sender As Object, ByVal e As EventArgs)
        AssignWavGroup()
    End Sub

    Private Sub DefinitionContextGroupColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ChangeWavGroupColor()
    End Sub

    Private Sub DefinitionContextGroupRemove_Click(ByVal sender As Object, ByVal e As EventArgs)
        Dim xChanged As Boolean = False
        For Each xIndex As Integer In LWAV.SelectedIndices
            If WavGroups.Remove(xIndex + 1) Then xChanged = True
        Next
        If Not xChanged Then Return

        PruneEmptyGroups()
        SaveWavNoteColors()
        LWAV.Invalidate()
        RefreshPanelAll()
    End Sub

#End Region

#Region "WAV list row colors"

    Private Sub LWAV_DrawItem(ByVal sender As Object, ByVal e As DrawItemEventArgs) Handles LWAV.DrawItem
        If e.Index < 0 OrElse e.Index >= LWAV.Items.Count Then Return

        Dim xText As String = LWAV.Items(e.Index).ToString()
        Dim xSelected As Boolean = (e.State And DrawItemState.Selected) <> 0

        Dim xBack As Color = LWAV.BackColor
        Dim xFore As Color = LWAV.ForeColor
        Dim xRowColor As Color
        Dim xHasColor As Boolean = TryGetWavColor(e.Index + 1, xRowColor)

        If xHasColor Then
            ' 色を設定したWAVは行ごと塗る。文字色は明るさで白/黒を選ぶ
            xBack = xRowColor
            Dim xLuma As Double = 0.299 * xRowColor.R + 0.587 * xRowColor.G + 0.114 * xRowColor.B
            xFore = If(xLuma > 140, Color.Black, Color.White)
        ElseIf xSelected Then
            xBack = SystemColors.Highlight
            xFore = SystemColors.HighlightText
        End If

        Using xBrush As New SolidBrush(xBack)
            e.Graphics.FillRectangle(xBrush, e.Bounds)
        End Using

        ' 色付きの行が選択されたときは、枠で選択を示す
        If xHasColor AndAlso xSelected Then
            Using xPen As New Pen(SystemColors.Highlight, 2.0F)
                e.Graphics.DrawRectangle(xPen, e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 3, e.Bounds.Height - 3)
            End Using
        End If

        TextRenderer.DrawText(e.Graphics, xText, LWAV.Font, e.Bounds, xFore,
                              TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix Or TextFormatFlags.EndEllipsis)
        If (e.State And DrawItemState.Focus) <> 0 AndAlso Not xHasColor Then e.DrawFocusRectangle()
    End Sub

#End Region

    Private Sub DefinitionContextSetNoteColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ChooseWavNoteColor()
    End Sub

    Private Sub DefinitionContextResetNoteColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ResetWavNoteColor()
    End Sub

#Region "Column names"

    ''' <summary>右クリックしたときにマウスがあった列。</summary>
    Private ColumnNameTargetColumn As Integer = -1

    Private Sub UpdateColumnNameMenu()
        Dim xPanel As Integer = EditorContextPanelIndex
        ColumnNameTargetColumn = -1
        If IsValidPanelIndex(xPanel) Then
            ColumnNameTargetColumn = GetColumnAtX(MouseMoveStatus.X, PanelhBMSCROLL(xPanel))
        End If

        Dim xJa As Boolean = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"
        Dim xHas As Boolean = ColumnNameTargetColumn >= 0 AndAlso GetColumnWidth(ColumnNameTargetColumn) > 0
        EditorContextSetColumnName.Visible = xHas
        EditorContextColumnNameSeparator.Visible = xHas
        If xHas Then
            Dim xTitle As String = nTitle(ColumnNameTargetColumn)
            If xTitle = "" Then xTitle = ColumnNameTargetColumn.ToString(CultureInfo.InvariantCulture)
            EditorContextSetColumnName.Text = If(xJa, "列名を設定... (" & xTitle & ")", "Set Column Name... (" & xTitle & ")")
        End If
    End Sub

    Private Sub EditorContextSetColumnName_Click(ByVal sender As Object, ByVal e As EventArgs)
        If ColumnNameTargetColumn < 0 Then Return

        Dim xJa As Boolean = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"
        Dim xCurrent As String = ""
        ColumnNames.TryGetValue(ColumnNameTargetColumn, xCurrent)

        Dim xTitle As String = nTitle(ColumnNameTargetColumn)
        Dim xPrompt As String = If(xJa,
                                   "「" & xTitle & "」の列名を入力してください。空にすると名前を消します。",
                                   "Enter a name for column " & xTitle & ". Leave empty to remove it.")
        Dim xName As String = Nothing

        Using xDialog As New TextInputDialog(xPrompt, If(xJa, "列名", "Column Name"), xCurrent)
            If xDialog.ShowDialog(Me) <> DialogResult.OK Then Return
            xName = xDialog.InputText.Trim()
        End Using

        If xName = "" Then
            ColumnNames.Remove(ColumnNameTargetColumn)
        Else
            ColumnNames(ColumnNameTargetColumn) = xName
        End If

        SaveWavNoteColors()
        RefreshPanelAll()
    End Sub

#End Region

End Class
