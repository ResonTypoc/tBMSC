Imports System.IO
Imports System.Globalization
Imports nBMSC.Editor

''' <summary>グリッドの位置に置く簡易メモ。位置は「小節番号 + 小節内の割合」で持つので、小節の長さを変えても同じ位置に付いてくる。</summary>
Public Class ChartMarker
    Public Property Measure As Integer
    Public Property Ratio As Double
    Public Property Text As String = ""
    Public Property Color As Color = Color.FromArgb(255, 190, 0)

    ''' <summary>1行のメモにそろえる(改行やタブはスペースにする)。</summary>
    Public Shared Function CleanText(ByVal xText As String) As String
        If xText Is Nothing Then Return ""
        Return xText.Replace(vbCr, " ").Replace(vbLf, " ").Replace(vbTab, " ").Trim()
    End Function
End Class

''' <summary>
''' マーカー(小節列に付けるメモ)。譜面ファイルと同じ場所の「譜面名.tbmsc」に保存する(BMS本体は変更しない)。
'''   marker 3 0.25 FFBE00 メモの内容    … 小節3の25%の位置
''' </summary>
Partial Public Class MainWindow

    Private ReadOnly Markers As New List(Of ChartMarker)

    Private mnMarkerSeparator As ToolStripSeparator
    Private mnMarkerAdd As ToolStripMenuItem
    Private mnMarkerPrev As ToolStripMenuItem
    Private mnMarkerNext As ToolStripMenuItem
    Private mnMarkerList As ToolStripMenuItem
    Private ReadOnly MarkerMenu As New ContextMenuStrip()

    Private MarkerMenuPosition As Double = 0
    Private MarkerMenuIndex As Integer = -1

    Private MarkerDragIndex As Integer = -1
    Private MarkerDragOffsetY As Integer = 0

    Private Const MarkerToolTipCodeBase As Integer = -2

#Region "Position helpers"

    Private Function MarkerVPosition(ByVal xMarker As ChartMarker) As Double
        Dim xMeasure As Integer = Math.Max(0, Math.Min(999, xMarker.Measure))
        Return MeasureBottom(xMeasure) + MeasureLength(xMeasure) * xMarker.Ratio
    End Function

    Private Sub SetMarkerPosition(ByVal xMarker As ChartMarker, ByVal xVPosition As Double)
        Dim xV As Double = Math.Max(0.0R, Math.Min(GetMaxVPosition() - 1.0R, xVPosition))
        Dim xMeasure As Integer = MeasureAtDisplacement(xV)
        Dim xLength As Double = If(MeasureLength(xMeasure) > 0.0R, MeasureLength(xMeasure), 192.0R)
        xMarker.Measure = xMeasure
        xMarker.Ratio = Math.Max(0.0R, (xV - MeasureBottom(xMeasure)) / xLength)
    End Sub

    ''' <summary>グリッドが有効なら、いちばん近いグリッド線に合わせる。</summary>
    Private Function SnapMarkerPosition(ByVal xVPosition As Double) As Double
        Dim xV As Double = Math.Max(0.0R, Math.Min(GetMaxVPosition() - 1.0R, xVPosition))
        If Not gSnap Then Return xV

        Dim xOffset As Double = MeasureBottom(MeasureAtDisplacement(xV))
        Dim xStep As Double = 192.0R / gDivide
        Return xOffset + Math.Round((xV - xOffset) / xStep) * xStep
    End Function

    Private Function PixelToVPosition(ByVal xY As Integer, ByVal xVS As Long, ByVal xHeight As Integer) As Double
        Return (xHeight - xVS * gxHeight - xY - 1) / gxHeight
    End Function

    Private Sub SortMarkers()
        Markers.Sort(Function(xA As ChartMarker, xB As ChartMarker) MarkerVPosition(xA).CompareTo(MarkerVPosition(xB)))
    End Sub

    Private Function MarkerPositionText(ByVal xMarker As ChartMarker) As String
        Dim xMeasure As Integer = Math.Max(0, Math.Min(999, xMarker.Measure))
        Return "[" & Add3Zeros(xMeasure) & "] +" & Math.Round(xMarker.Ratio * MeasureLength(xMeasure), 1).ToString(CultureInfo.InvariantCulture)
    End Function

    Private Function MarkerFlagHeight() As Integer
        Return vo.ColumnTitleFont.Height + 2
    End Function

    Private Function IsInMeasureColumn(ByVal xX As Integer, ByVal xHS As Long) As Boolean
        Dim xWidth As Integer = CInt(GetColumnWidth(niMeasure) * gxWidth)
        If xWidth <= 0 Then Return False

        Dim xLeft As Integer = HorizontalPositiontoDisplay(nLeft(niMeasure), xHS)
        Return xX >= xLeft AndAlso xX < xLeft + xWidth
    End Function

    ''' <summary>小節列のマーカー(旗の部分)に当たっていれば、その番号を返す。</summary>
    Private Function MarkerHitIndex(ByVal e As MouseEventArgs, ByVal xHS As Long, ByVal xVS As Long, ByVal xHeight As Integer) As Integer
        If Markers.Count = 0 OrElse Not IsInMeasureColumn(e.X, xHS) Then Return -1

        Dim xFlagH As Integer = MarkerFlagHeight()
        For xI As Integer = Markers.Count - 1 To 0 Step -1
            Dim xY As Integer = NoteRowToPanelHeight(MarkerVPosition(Markers(xI)), xVS, xHeight)
            If e.Y >= xY - 3 AndAlso e.Y <= xY + xFlagH Then Return xI
        Next

        Return -1
    End Function

#End Region

#Region "Draw"

    ''' <summary>小節列にマーカーの旗を、レーンにはうっすらした線を描く。</summary>
    Private Sub DrawMarkers(ByVal e1 As BufferedGraphics, ByVal xTWidth As Integer, ByVal xTHeight As Integer, ByVal xVS As Integer, ByVal xHS As Integer)
        If Markers.Count = 0 Then Return

        Dim xColWidth As Integer = CInt(GetColumnWidth(niMeasure) * gxWidth)
        If xColWidth <= 2 Then Return

        Dim xLeft As Integer = HorizontalPositiontoDisplay(nLeft(niMeasure), xHS)
        Dim xFlagH As Integer = MarkerFlagHeight()

        Using xFormat As New StringFormat(StringFormatFlags.NoWrap)
            xFormat.Trimming = StringTrimming.EllipsisCharacter
            xFormat.LineAlignment = StringAlignment.Center

            For Each xMarker As ChartMarker In Markers
                Dim xY As Integer = NoteRowToPanelHeight(MarkerVPosition(xMarker), xVS, xTHeight)
                If xY + xFlagH < 0 OrElse xY - 2 > xTHeight Then Continue For

                Using xLinePen As New Pen(Color.FromArgb(90, xMarker.Color))
                    e1.Graphics.DrawLine(xLinePen, 0, xY, xTWidth, xY)
                End Using

                Dim xRect As New Rectangle(xLeft + 1, xY, xColWidth - 2, xFlagH)
                Using xBrush As New SolidBrush(Color.FromArgb(230, xMarker.Color))
                    e1.Graphics.FillRectangle(xBrush, xRect)
                End Using
                Using xPen As New Pen(xMarker.Color, 2.0F)
                    e1.Graphics.DrawLine(xPen, xLeft, xY, xLeft + xColWidth, xY)
                End Using

                Dim xLuma As Double = 0.299 * xMarker.Color.R + 0.587 * xMarker.Color.G + 0.114 * xMarker.Color.B
                Dim xTextBrush As Brush = If(xLuma > 140, Brushes.Black, Brushes.White)
                e1.Graphics.DrawString(xMarker.Text, vo.ColumnTitleFont, xTextBrush,
                                       New RectangleF(xRect.X + 1, xRect.Y, xRect.Width - 1, xRect.Height), xFormat)
            Next
        End Using
    End Sub

#End Region

#Region "Add / edit / delete"

    Private Sub AddMarkerAt(ByVal xVPosition As Double)
        Dim xV As Double = SnapMarkerPosition(xVPosition)

        ' 同じ位置にあるなら、そのメモを編集する
        For xI As Integer = 0 To Markers.Count - 1
            If Math.Abs(MarkerVPosition(Markers(xI)) - xV) < 0.001R Then
                EditMarker(xI)
                Return
            End If
        Next

        Dim xText As String = ChartMarker.CleanText(ShowTextInput(If(IsJapaneseUi(), "メモ", "Memo"), If(IsJapaneseUi(), "マーカーを追加", "Add Marker")))
        If xText = "" Then Return

        Dim xMarker As New ChartMarker With {.Text = xText}
        SetMarkerPosition(xMarker, xV)
        Markers.Add(xMarker)
        SortMarkers()
        MarkersChanged()
    End Sub

    Private Sub EditMarker(ByVal xIndex As Integer)
        If xIndex < 0 OrElse xIndex >= Markers.Count Then Return

        Dim xText As String = ChartMarker.CleanText(ShowTextInput(If(IsJapaneseUi(), "メモ", "Memo"),
                                                                  If(IsJapaneseUi(), "マーカーを編集", "Edit Marker"),
                                                                  Markers(xIndex).Text))
        If xText = "" Then Return

        Markers(xIndex).Text = xText
        MarkersChanged()
    End Sub

    Private Sub ChangeMarkerColor(ByVal xIndex As Integer)
        If xIndex < 0 OrElse xIndex >= Markers.Count Then Return

        Dim xColor As Color
        If Not PickNoteColor(Markers(xIndex).Color, xColor) Then Return

        Markers(xIndex).Color = xColor
        MarkersChanged()
    End Sub

    Private Sub DeleteMarker(ByVal xIndex As Integer)
        If xIndex < 0 OrElse xIndex >= Markers.Count Then Return

        Dim xJa As Boolean = IsJapaneseUi()
        Dim xMessage As String = If(xJa, "このマーカーを削除しますか?", "Delete this marker?") & vbCrLf & Markers(xIndex).Text
        If MessageBox.Show(Me, xMessage, If(xJa, "マーカー", "Marker"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then Return

        Markers.RemoveAt(xIndex)
        MarkersChanged()
    End Sub

    Private Sub MarkersChanged()
        HideNoteToolTip()
        SaveWavNoteColors()
        RefreshPanelAll()
    End Sub

#End Region

#Region "Mouse"

    ''' <summary>小節列のマーカーを左クリック: ドラッグで移動、ダブルクリックでメモを編集。</summary>
    Private Function TryBeginMarkerDrag(ByVal e As MouseEventArgs, ByVal xHS As Long, ByVal xVS As Long, ByVal xHeight As Integer) As Boolean
        Dim xIndex As Integer = MarkerHitIndex(e, xHS, xVS, xHeight)
        If xIndex < 0 Then Return False

        HideNoteToolTip()
        If e.Clicks >= 2 Then
            EditMarker(xIndex)
            Return True
        End If

        MarkerDragIndex = xIndex
        MarkerDragOffsetY = e.Y - NoteRowToPanelHeight(MarkerVPosition(Markers(xIndex)), xVS, xHeight)
        Return True
    End Function

    Private Sub ContinueMarkerDrag(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer)
        If MarkerDragIndex < 0 OrElse MarkerDragIndex >= Markers.Count Then Return

        Dim xV As Double = SnapMarkerPosition(PixelToVPosition(e.Y - MarkerDragOffsetY, xVS, xHeight))
        Dim xMarker As ChartMarker = Markers(MarkerDragIndex)
        If Math.Abs(MarkerVPosition(xMarker) - xV) < 0.001R Then Return

        SetMarkerPosition(xMarker, xV)
        RefreshPanelAll()
    End Sub

    Private Sub EndMarkerDrag()
        If MarkerDragIndex < 0 Then Return

        MarkerDragIndex = -1
        SortMarkers()
        MarkersChanged()
    End Sub

    ''' <summary>小節列の右クリックでマーカー用のメニューを出す。出したら True を返す。</summary>
    Private Function TryShowMarkerMenu(ByVal xControl As Control, ByVal e As MouseEventArgs, ByVal xHS As Long, ByVal xVS As Long, ByVal xHeight As Integer) As Boolean
        If xControl Is Nothing OrElse Not IsInMeasureColumn(e.X, xHS) Then Return False

        Dim xJa As Boolean = IsJapaneseUi()
        MarkerMenuIndex = MarkerHitIndex(e, xHS, xVS, xHeight)
        MarkerMenuPosition = PixelToVPosition(e.Y, xVS, xHeight)

        MarkerMenu.Items.Clear()
        If MarkerMenuIndex >= 0 Then
            AddMarkerMenuItem(If(xJa, "メモを編集...", "Edit Memo..."), Sub() EditMarker(MarkerMenuIndex))
            AddMarkerMenuItem(If(xJa, "色を変更...", "Change Color..."), Sub() ChangeMarkerColor(MarkerMenuIndex))
            AddMarkerMenuItem(If(xJa, "マーカーを削除", "Delete Marker"), Sub() DeleteMarker(MarkerMenuIndex))
        Else
            AddMarkerMenuItem(If(xJa, "ここにマーカーを追加...", "Add Marker Here..."), Sub() AddMarkerAt(MarkerMenuPosition))
        End If
        MarkerMenu.Items.Add(New ToolStripSeparator())
        AddMarkerMenuItem(If(xJa, "マーカー一覧...", "Marker List..."), AddressOf OpenMarkerList)

        MarkerMenu.Show(xControl, e.Location)
        Return True
    End Function

    Private Sub AddMarkerMenuItem(ByVal xText As String, ByVal xAction As Action)
        Dim xItem As New ToolStripMenuItem(xText)
        AddHandler xItem.Click, Sub(sender As Object, e As EventArgs) xAction()
        MarkerMenu.Items.Add(xItem)
    End Sub

    Private Sub UpdateMarkerToolTip(ByVal xSender As Control, ByVal xIndex As Integer, ByVal e As MouseEventArgs)
        Dim xCode As Integer = MarkerToolTipCodeBase - xIndex
        If xCode = ToolTipNoteIndex AndAlso Object.ReferenceEquals(xSender, ToolTipPanel) Then Return

        HideNoteToolTip()
        If xIndex < 0 OrElse xIndex >= Markers.Count Then Return

        ToolTipNoteIndex = xCode
        ToolTipPanel = xSender
        ToolTipUniversal.Show(MarkerPositionText(Markers(xIndex)) & vbCrLf & Markers(xIndex).Text, xSender, e.X + 16, e.Y + 22)
    End Sub

#End Region

#Region "Menu and jump"

    Private Sub InitializeMarkers()
        Dim xJa As Boolean = IsJapaneseUi()

        mnMarkerSeparator = New ToolStripSeparator()
        mnMarkerAdd = New ToolStripMenuItem(If(xJa, "マーカーを追加(カーソル位置)", "Add Marker at Cursor")) With {.Name = "mnMarkerAdd", .ShortcutKeys = Keys.F4}
        mnMarkerPrev = New ToolStripMenuItem(If(xJa, "前のマーカーへ", "Previous Marker")) With {.Name = "mnMarkerPrev", .ShortcutKeys = Keys.F8}
        mnMarkerNext = New ToolStripMenuItem(If(xJa, "次のマーカーへ", "Next Marker")) With {.Name = "mnMarkerNext", .ShortcutKeys = Keys.F9}
        mnMarkerList = New ToolStripMenuItem(If(xJa, "マーカー一覧...", "Marker List...")) With {.Name = "mnMarkerList"}

        AddHandler mnMarkerAdd.Click, Sub(sender As Object, e As EventArgs) AddMarkerAtCursor()
        AddHandler mnMarkerPrev.Click, Sub(sender As Object, e As EventArgs) GotoMarker(-1)
        AddHandler mnMarkerNext.Click, Sub(sender As Object, e As EventArgs) GotoMarker(1)
        AddHandler mnMarkerList.Click, Sub(sender As Object, e As EventArgs) OpenMarkerList()

        mnEdit.DropDownItems.AddRange(New ToolStripItem() {mnMarkerSeparator, mnMarkerAdd, mnMarkerPrev, mnMarkerNext, mnMarkerList})
    End Sub

    ''' <summary>マウスカーソルの位置(グリッドに合わせる)にマーカーを追加する。</summary>
    Private Sub AddMarkerAtCursor()
        If Not IsValidPanelIndex(PanelFocus) Then Return
        AddMarkerAt(CDbl(GetMouseVPosition(False)))
    End Sub

    Private Sub ScrollToMarker(ByVal xMarker As ChartMarker)
        If Not IsValidPanelIndex(PanelFocus) Then Return

        Dim xSpan As Double = spMain(PanelFocus).Height / gxHeight
        Dim xBottom As Double = Math.Max(0.0R, MarkerVPosition(xMarker) - xSpan / 2.0R)
        SetPanelVScroll(PanelFocus, -CInt(xBottom))
        RefreshPanelAll()
    End Sub

    ''' <summary>表示している範囲の中央から見て、前(-1)または次(1)のマーカーへ移動する(端まで行ったら反対側へ戻る)。</summary>
    Private Sub GotoMarker(ByVal xDirection As Integer)
        If Markers.Count = 0 OrElse Not IsValidPanelIndex(PanelFocus) Then Return

        Dim xCenter As Double = -PanelVScroll(PanelFocus) + spMain(PanelFocus).Height / gxHeight / 2.0R
        Dim xTarget As ChartMarker = Nothing

        If xDirection > 0 Then
            For Each xMarker As ChartMarker In Markers
                If MarkerVPosition(xMarker) > xCenter + 2.0R Then xTarget = xMarker : Exit For
            Next
            If xTarget Is Nothing Then xTarget = Markers(0)
        Else
            For xI As Integer = Markers.Count - 1 To 0 Step -1
                If MarkerVPosition(Markers(xI)) < xCenter - 2.0R Then xTarget = Markers(xI) : Exit For
            Next
            If xTarget Is Nothing Then xTarget = Markers(Markers.Count - 1)
        End If

        ScrollToMarker(xTarget)
    End Sub

    Private Sub OpenMarkerList()
        Dim xJumpTarget As ChartMarker = Nothing
        Dim xChanged As Boolean = False

        Using xDialog As New MarkerListDialog(Markers, AddressOf MarkerPositionText)
            xDialog.ShowDialog(Me)
            xJumpTarget = xDialog.JumpTarget
            xChanged = xDialog.Changed
        End Using

        If xChanged Then MarkersChanged()
        If xJumpTarget IsNot Nothing AndAlso Markers.Contains(xJumpTarget) Then ScrollToMarker(xJumpTarget)
    End Sub

#End Region

End Class
