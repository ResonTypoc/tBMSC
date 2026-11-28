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

    Private Sub ClearChartDecorations()
        WavNoteColors.Clear()
        ColumnNames.Clear()
    End Sub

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
                If xLegacy AndAlso xParts.Length = 2 Then
                    ReadWavColorLine(xParts(0), xParts(1))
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

            If WavNoteColors.Count = 0 AndAlso ColumnNames.Count = 0 Then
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

            File.WriteAllLines(xPath, xLines)
        Catch
            ' 保存失敗でも編集は続行できるようにする
        End Try
    End Sub

    ''' <summary>色指定があれば上書きして True を返す。</summary>
    Private Function TryApplyWavNoteColor(ByVal sNote As Note, ByRef bright As Color, ByRef dark As Color) As Boolean
        If Not ShowWavNoteColors OrElse WavNoteColors.Count = 0 Then Return False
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
        Dim xOrig As Color = Color.FromArgb(160, 32, 240)
        WavNoteColors.TryGetValue(xFirst, xOrig)

        ' 標準の色選択ダイアログに、固定のパレット(ユーザーが変えた分も保存)を表示する
        Using xDialog As New ColorDialog()
            xDialog.AllowFullOpen = True
            xDialog.FullOpen = True
            xDialog.AnyColor = True
            xDialog.CustomColors = LoadNotePalette()
            xDialog.Color = xOrig

            If xDialog.ShowDialog(Me) <> DialogResult.OK Then Return

            SaveNotePalette(xDialog.CustomColors)

            For Each xIndex As Integer In LWAV.SelectedIndices
                WavNoteColors(xIndex + 1) = Color.FromArgb(255, xDialog.Color)
            Next
        End Using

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
