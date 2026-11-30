Imports System.Globalization
Imports System.Linq
Imports nBMSC.Editor

''' <summary>BPM変化(IsStop=False)またはSTOP(IsStop=True)。</summary>
Friend Structure NoteTimingEvent
    Public V As Double
    Public IsStop As Boolean
    ''' <summary>BPM変化ならBPM、STOPなら停止の長さ(192分音符を1とした値)。</summary>
    Public Value As Double
End Structure

''' <summary>譜面上の位置(VPosition)と時刻(秒)を相互に変換する。BPM変化とSTOPを反映する。</summary>
Friend Class NoteTimeMap
    Private ReadOnly PointV As New List(Of Double)
    Private ReadOnly PointTimeBefore As New List(Of Double)
    Private ReadOnly PointTimeAfter As New List(Of Double)
    Private ReadOnly PointSecPerV As New List(Of Double)

    Private Shared Function SecPerV(ByVal xBpm As Double) As Double
        Return 60.0R / xBpm / 48.0R
    End Function

    Public Sub New(ByVal xInitialBpm As Double, ByVal xEvents As List(Of NoteTimingEvent))
        Dim xBpm As Double = If(xInitialBpm > 0.0R, xInitialBpm, 120.0R)
        Dim xSpv As Double = SecPerV(xBpm)

        PointV.Add(-1.0R)
        PointTimeBefore.Add(0.0R)
        PointTimeAfter.Add(0.0R)
        PointSecPerV.Add(xSpv)

        Dim xCurV As Double = 0.0R
        Dim xTime As Double = 0.0R
        For Each xEvent As NoteTimingEvent In xEvents
            xTime += (xEvent.V - xCurV) * xSpv
            xCurV = xEvent.V

            Dim xBefore As Double = xTime
            If xEvent.IsStop Then
                xTime += 60.0R / xBpm * (xEvent.Value / 48.0R)
            ElseIf xEvent.Value > 0.0R Then
                xBpm = xEvent.Value
                xSpv = SecPerV(xBpm)
            End If

            PointV.Add(xCurV)
            PointTimeBefore.Add(xBefore)
            PointTimeAfter.Add(xTime)
            PointSecPerV.Add(xSpv)
        Next
    End Sub

    ''' <summary>位置の時刻。その位置にあるSTOPは、その位置のノーツのあとに起こるものとして数える。</summary>
    Public Function TimeAtV(ByVal xV As Double) As Double
        For xI As Integer = PointV.Count - 1 To 0 Step -1
            If PointV(xI) < xV Then Return PointTimeAfter(xI) + (xV - Math.Max(PointV(xI), 0.0R)) * PointSecPerV(xI)
        Next
        Return 0.0R
    End Function

    Public Function VAtTime(ByVal xTime As Double) As Double
        For xI As Integer = PointV.Count - 1 To 0 Step -1
            If PointTimeBefore(xI) <= xTime Then
                Dim xV As Double = Math.Max(PointV(xI), 0.0R)
                If xTime < PointTimeAfter(xI) Then Return xV
                Return xV + (xTime - PointTimeAfter(xI)) / PointSecPerV(xI)
            End If
        Next
        Return 0.0R
    End Function
End Class

''' <summary>
''' 譜面分析: 配置したノーツを時刻順に数えて、時間ごとの分布と密度を出す。
''' 数えるのは1P/2Pのレーンの通常ノーツで、地雷・見えないノーツは除く。ロングは始点だけを1つと数える。
''' </summary>
Partial Public Class MainWindow

    Private mnNoteAnalysis As ToolStripMenuItem
    Private NoteAnalysisWindow As NoteAnalysisDialog = Nothing

    Private Structure AnalysisNote
        Public V As Double
        Public IsScratch As Boolean
        Public IsLong As Boolean
    End Structure

    Private Sub InitializeNoteAnalysis()
        mnNoteAnalysis = New ToolStripMenuItem(If(IsJapaneseUi(), "譜面分析...", "Chart Analysis...")) With {.Name = "mnNoteAnalysis"}
        AddHandler mnNoteAnalysis.Click, Sub(sender As Object, e As EventArgs) ShowNoteAnalysis()
        mnEdit.DropDownItems.Add(mnNoteAnalysis)
    End Sub

    Private Sub ShowNoteAnalysis()
        If NoteAnalysisWindow IsNot Nothing AndAlso Not NoteAnalysisWindow.IsDisposed Then
            NoteAnalysisWindow.Activate()
            Return
        End If

        NoteAnalysisWindow = New NoteAnalysisDialog(AddressOf BuildNoteAnalysis, AddressOf ScrollToVPosition)
        AddHandler NoteAnalysisWindow.FormClosed, Sub(sender As Object, e As FormClosedEventArgs) NoteAnalysisWindow = Nothing
        NoteAnalysisWindow.Show(Me)
    End Sub

    Private Sub ScrollToVPosition(ByVal xVPosition As Double)
        If Not IsValidPanelIndex(PanelFocus) Then Return

        Dim xSpan As Double = spMain(PanelFocus).Height / gxHeight
        SetPanelVScroll(PanelFocus, -CInt(Math.Max(0.0R, xVPosition - xSpan / 2.0R)))
        RefreshPanelAll()
    End Sub

    Private Function IsAnalysisColumn(ByVal xColumn As Integer) As Boolean
        If xColumn >= niA1 AndAlso xColumn <= niAQ Then Return column(xColumn).isVisible
        If xColumn >= niD1 AndAlso xColumn <= niDQ Then Return column(xColumn).isVisible
        Return False
    End Function

    Private Function BuildNoteAnalysis() As NoteAnalysisData
        Dim xData As New NoteAnalysisData()

        ' 時刻の計算に使うBPM変化とSTOP
        Dim xEvents As New List(Of NoteTimingEvent)
        For xI As Integer = 1 To UBound(Notes)
            If Notes(xI).VPosition < 0 OrElse Notes(xI).Value <= 0 Then Continue For
            If Notes(xI).ColumnIndex = niBPM Then
                xEvents.Add(New NoteTimingEvent With {.V = Notes(xI).VPosition, .IsStop = False, .Value = Notes(xI).Value / 10000.0R})
            ElseIf Notes(xI).ColumnIndex = niSTOP Then
                xEvents.Add(New NoteTimingEvent With {.V = Notes(xI).VPosition, .IsStop = True, .Value = Notes(xI).Value / 10000.0R})
            End If
        Next
        xEvents.Sort(Function(xA As NoteTimingEvent, xB As NoteTimingEvent)
                         Dim xCompare As Integer = xA.V.CompareTo(xB.V)
                         If xCompare <> 0 Then Return xCompare
                         Return xA.IsStop.CompareTo(xB.IsStop)
                     End Function)

        Dim xInitialBpm As Double = Notes(0).Value / 10000.0R
        Dim xMap As New NoteTimeMap(xInitialBpm, xEvents)

        ' 数えるノーツを集める
        Dim xList As New List(Of AnalysisNote)
        Dim xLongStarts As New Dictionary(Of Integer, List(Of Double))

        For xI As Integer = 1 To UBound(Notes)
            Dim xNote As Note = Notes(xI)
            If Not IsAnalysisColumn(xNote.ColumnIndex) Then Continue For
            If xNote.Landmine OrElse xNote.Hidden Then Continue For
            If Not IsNoteInCurrentRandomResult(xNote) Then Continue For

            Dim xScratch As Boolean = xNote.ColumnIndex = niA1 OrElse xNote.ColumnIndex = niD1

            If NTInput Then
                xList.Add(New AnalysisNote With {.V = xNote.VPosition, .IsScratch = xScratch, .IsLong = xNote.Length <> 0})
            ElseIf xNote.LongNote Then
                ' 始点と終点が交互に並ぶので、列ごとに集めてあとで始点だけを取る
                Dim xStarts As List(Of Double) = Nothing
                If Not xLongStarts.TryGetValue(xNote.ColumnIndex, xStarts) Then
                    xStarts = New List(Of Double)
                    xLongStarts(xNote.ColumnIndex) = xStarts
                End If
                xStarts.Add(xNote.VPosition)
            ElseIf LnObj <> 0 AndAlso xNote.Value \ 10000 = LnObj Then
                ' #LNOBJ の終点は数えない
            Else
                xList.Add(New AnalysisNote With {.V = xNote.VPosition, .IsScratch = xScratch, .IsLong = False})
            End If
        Next

        For Each xPair As KeyValuePair(Of Integer, List(Of Double)) In xLongStarts
            xPair.Value.Sort()
            Dim xScratch As Boolean = xPair.Key = niA1 OrElse xPair.Key = niD1
            For xI As Integer = 0 To xPair.Value.Count - 1 Step 2
                xList.Add(New AnalysisNote With {.V = xPair.Value(xI), .IsScratch = xScratch, .IsLong = True})
            Next
        Next

        If xList.Count = 0 Then Return xData
        xList.Sort(Function(xA As AnalysisNote, xB As AnalysisNote) xA.V.CompareTo(xB.V))

        Dim xTimes(xList.Count - 1) As Double
        For xI As Integer = 0 To xList.Count - 1
            xTimes(xI) = xMap.TimeAtV(xList(xI).V)
            xData.TotalNotes += 1
            If xList(xI).IsScratch Then xData.ScratchNotes += 1 Else xData.KeyNotes += 1
            If xList(xI).IsLong Then xData.LongNotes += 1
        Next

        xData.FirstTime = xTimes(0)
        xData.LastTime = xTimes(xTimes.Length - 1)
        Dim xSpan As Double = xData.LastTime - xData.FirstTime

        ' 密度
        xData.AverageDensity = xData.TotalNotes / Math.Max(xSpan, 1.0R)

        Dim xEnd As Integer = 0
        For xStart As Integer = 0 To xTimes.Length - 1
            If xEnd < xStart Then xEnd = xStart
            Do While xEnd < xTimes.Length AndAlso xTimes(xEnd) < xTimes(xStart) + 1.0R
                xEnd += 1
            Loop
            If xEnd - xStart > xData.MaxDensity Then
                xData.MaxDensity = xEnd - xStart
                xData.MaxDensityTime = xTimes(xStart)
            End If
        Next

        xData.EndWindow = Math.Min(Math.Max(10.0R, xSpan * 0.2R), Math.Max(xSpan, 1.0R))
        Dim xEndCount As Integer = 0
        For xI As Integer = 0 To xTimes.Length - 1
            If xTimes(xI) > xData.LastTime - xData.EndWindow Then xEndCount += 1
        Next
        xData.EndDensity = xEndCount / xData.EndWindow

        ' BPMの範囲(最後のノーツまでに使われるもの)
        Dim xLastV As Double = xList(xList.Count - 1).V
        Dim xBpmValues As New List(Of Double)
        Dim xInitialUsed As Boolean = True
        For Each xEvent As NoteTimingEvent In xEvents
            If xEvent.IsStop OrElse xEvent.V > xLastV Then Continue For
            If xEvent.V <= 0.0R Then xInitialUsed = False
            If xEvent.Value > 0.0R Then xBpmValues.Add(xEvent.Value)
        Next
        If xInitialUsed AndAlso xInitialBpm > 0.0R Then xBpmValues.Add(xInitialBpm)
        If xBpmValues.Count = 0 Then xBpmValues.Add(If(xInitialBpm > 0.0R, xInitialBpm, 120.0R))
        xData.MinBpm = xBpmValues.Min()
        xData.MaxBpm = xBpmValues.Max()

        ' グラフの区間(だいたい150本以内になる長さ)
        xData.BinSeconds = Math.Max(1.0R, Math.Ceiling(xData.LastTime / 150.0R))
        Dim xBinCount As Integer = CInt(Math.Floor(xData.LastTime / xData.BinSeconds)) + 1
        ReDim xData.BinKey(xBinCount - 1)
        ReDim xData.BinScratch(xBinCount - 1)
        ReDim xData.BinBpm(xBinCount - 1)
        ReDim xData.BinVPosition(xBinCount - 1)

        For xI As Integer = 0 To xTimes.Length - 1
            Dim xBin As Integer = Math.Min(xBinCount - 1, CInt(Math.Floor(xTimes(xI) / xData.BinSeconds)))
            If xList(xI).IsScratch Then xData.BinScratch(xBin) += 1 Else xData.BinKey(xBin) += 1
        Next

        For xBin As Integer = 0 To xBinCount - 1
            Dim xV As Double = xMap.VAtTime(xBin * xData.BinSeconds)
            xData.BinVPosition(xBin) = xV

            Dim xBpm As Double = If(xInitialBpm > 0.0R, xInitialBpm, 120.0R)
            For Each xEvent As NoteTimingEvent In xEvents
                If xEvent.V > xV Then Exit For
                If Not xEvent.IsStop AndAlso xEvent.Value > 0.0R Then xBpm = xEvent.Value
            Next
            xData.BinBpm(xBin) = xBpm
        Next

        Return xData
    End Function

End Class
