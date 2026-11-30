Imports System.Globalization
Imports System.Windows.Forms

''' <summary>譜面分析の結果。ノーツの時刻から集計した、時間ごとの分布と密度。</summary>
Public Class NoteAnalysisData
    Public TotalNotes As Integer
    Public KeyNotes As Integer
    Public ScratchNotes As Integer
    Public LongNotes As Integer

    Public FirstTime As Double
    Public LastTime As Double
    Public MinBpm As Double
    Public MaxBpm As Double

    Public AverageDensity As Double
    Public MaxDensity As Integer
    Public MaxDensityTime As Double
    Public EndDensity As Double
    Public EndWindow As Double

    ''' <summary>グラフの1区間の長さ(秒)。</summary>
    Public BinSeconds As Double = 1.0R
    Public BinKey() As Integer = {}
    Public BinScratch() As Integer = {}
    Public BinBpm() As Double = {}
    Public BinVPosition() As Double = {}

    Public ReadOnly Property BinCount As Integer
        Get
            Return BinKey.Length
        End Get
    End Property

    Public Shared Function FormatTime(ByVal xSeconds As Double) As String
        Dim xMinutes As Integer = CInt(Math.Floor(xSeconds / 60.0R))
        Dim xRest As Double = xSeconds - xMinutes * 60.0R
        Return xMinutes.ToString(CultureInfo.InvariantCulture) & ":" & xRest.ToString("00.0", CultureInfo.InvariantCulture)
    End Function
End Class

''' <summary>時間ごとのノーツ数の棒グラフ(通常+スクラッチを積み上げ、BPMを線で重ねる)。</summary>
Public Class NoteGraphPanel
    Inherits Panel

    Private Const LeftMargin As Integer = 40
    Private Const BottomMargin As Integer = 20
    Private Const TopMargin As Integer = 8
    Private Const RightMargin As Integer = 8

    Public Property Data As NoteAnalysisData

    Public Sub New()
        DoubleBuffered = True
        ResizeRedraw = True
    End Sub

    Private Function PlotWidth() As Integer
        Return Math.Max(1, Width - LeftMargin - RightMargin)
    End Function

    Private Function PlotHeight() As Integer
        Return Math.Max(1, Height - TopMargin - BottomMargin)
    End Function

    ''' <summary>x座標にあたる区間の番号。範囲外なら -1。</summary>
    Public Function BinAt(ByVal xX As Integer) As Integer
        If Data Is Nothing OrElse Data.BinCount = 0 Then Return -1
        If xX < LeftMargin OrElse xX >= LeftMargin + PlotWidth() Then Return -1

        Dim xIndex As Integer = CInt(Math.Floor((xX - LeftMargin) / (PlotWidth() / CDbl(Data.BinCount))))
        If xIndex < 0 OrElse xIndex >= Data.BinCount Then Return -1
        Return xIndex
    End Function

    Private Shared Function NiceMax(ByVal xValue As Double) As Double
        Dim xStep As Double = If(xValue > 60, 20.0R, If(xValue > 20, 10.0R, 5.0R))
        Return Math.Max(xStep, Math.Ceiling(xValue / xStep) * xStep)
    End Function

    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        MyBase.OnPaint(e)
        Dim xG As Graphics = e.Graphics
        xG.Clear(BackColor)

        If Data Is Nothing OrElse Data.BinCount = 0 Then
            Using xBrush As New SolidBrush(Color.Gray)
                xG.DrawString("-", Font, xBrush, LeftMargin, TopMargin)
            End Using
            Return
        End If

        Dim xPlotW As Integer = PlotWidth()
        Dim xPlotH As Integer = PlotHeight()
        Dim xBottom As Integer = TopMargin + xPlotH

        Dim xPeak As Double = 1.0R
        For xI As Integer = 0 To Data.BinCount - 1
            xPeak = Math.Max(xPeak, (Data.BinKey(xI) + Data.BinScratch(xI)) / Data.BinSeconds)
        Next
        Dim xMax As Double = NiceMax(xPeak)

        Using xGridPen As New Pen(Color.FromArgb(70, 70, 70))
            Using xTextBrush As New SolidBrush(Color.FromArgb(170, 170, 170))
                For xLine As Integer = 0 To 4
                    Dim xValue As Double = xMax * xLine / 4.0R
                    Dim xY As Integer = xBottom - CInt(xPlotH * xLine / 4.0R)
                    xG.DrawLine(xGridPen, LeftMargin, xY, LeftMargin + xPlotW, xY)
                    xG.DrawString(xValue.ToString("0", CultureInfo.InvariantCulture), Font, xTextBrush, 2, xY - Font.Height \ 2)
                Next

                ' 時刻の目盛り(だいたい10個前後)
                Dim xTotalSec As Double = Data.BinCount * Data.BinSeconds
                Dim xTick As Double = Math.Max(Data.BinSeconds, Math.Ceiling(xTotalSec / 10.0R / 5.0R) * 5.0R)
                Dim xT As Double = 0
                Do While xT <= xTotalSec
                    Dim xX As Integer = LeftMargin + CInt(xPlotW * xT / xTotalSec)
                    xG.DrawLine(xGridPen, xX, TopMargin, xX, xBottom)
                    xG.DrawString(NoteAnalysisData.FormatTime(xT).TrimEnd("0"c).TrimEnd("."c), Font, xTextBrush, xX + 1, xBottom + 2)
                    xT += xTick
                Loop
            End Using
        End Using

        Dim xBarW As Double = xPlotW / CDbl(Data.BinCount)
        Using xKeyBrush As New SolidBrush(Color.FromArgb(80, 170, 255))
            Using xScratchBrush As New SolidBrush(Color.FromArgb(255, 90, 90))
                For xI As Integer = 0 To Data.BinCount - 1
                    Dim xKeyH As Double = Data.BinKey(xI) / Data.BinSeconds / xMax * xPlotH
                    Dim xScrH As Double = Data.BinScratch(xI) / Data.BinSeconds / xMax * xPlotH
                    Dim xX As Single = CSng(LeftMargin + xI * xBarW)
                    Dim xW As Single = CSng(Math.Max(1.0R, xBarW - 1.0R))
                    If xKeyH > 0 Then xG.FillRectangle(xKeyBrush, xX, CSng(xBottom - xKeyH), xW, CSng(xKeyH))
                    If xScrH > 0 Then xG.FillRectangle(xScratchBrush, xX, CSng(xBottom - xKeyH - xScrH), xW, CSng(xScrH))
                Next
            End Using
        End Using

        ' BPM(折れ線)
        If Data.MaxBpm > 0 Then
            Dim xBpmScale As Double = Data.MaxBpm * 1.25R
            Dim xPoints As New List(Of PointF)
            For xI As Integer = 0 To Data.BinCount - 1
                Dim xY As Single = CSng(xBottom - xPlotH * Data.BinBpm(xI) / xBpmScale)
                xPoints.Add(New PointF(CSng(LeftMargin + xI * xBarW), xY))
                xPoints.Add(New PointF(CSng(LeftMargin + (xI + 1) * xBarW), xY))
            Next
            If xPoints.Count >= 2 Then
                Using xPen As New Pen(Color.FromArgb(80, 230, 80), 1.5F)
                    xG.DrawLines(xPen, xPoints.ToArray())
                End Using
            End If
        End If
    End Sub
End Class

''' <summary>譜面分析(ノーツ分布グラフと密度)。ノーツを置いたあとに「更新」するか、ウィンドウを選び直すと再計算する。</summary>
Public Class NoteAnalysisDialog
    Private ReadOnly Compute As Func(Of NoteAnalysisData)
    Private ReadOnly JumpTo As Action(Of Double)
    Private Data As NoteAnalysisData
    Private Japanese As Boolean

    Public Sub New(ByVal compute As Func(Of NoteAnalysisData), ByVal jumpTo As Action(Of Double))
        InitializeComponent()
        Me.Compute = compute
        Me.JumpTo = jumpTo
        Japanese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"

        Text = If(Japanese, "譜面分析", "Chart Analysis")
        ColumnItem.Text = If(Japanese, "項目", "Item")
        ColumnValue.Text = If(Japanese, "値", "Value")
        RefreshButton.Text = If(Japanese, "更新", "Refresh")
        CloseDialogButton.Text = If(Japanese, "閉じる", "Close")
        HoverLabel.Text = If(Japanese, "グラフにマウスを乗せると、その時間の情報が出ます。クリックでその位置へ移動します。",
                             "Hover the graph for details. Click to jump to that position.")
    End Sub

    Protected Overrides Sub OnActivated(ByVal e As EventArgs)
        MyBase.OnActivated(e)
        RefreshData()
    End Sub

    Private Sub RefreshData()
        Try
            Data = Compute()
        Catch
            Data = New NoteAnalysisData()
        End Try

        Graph.Data = Data
        Graph.Invalidate()
        FillList()
    End Sub

    Private Sub AddRow(ByVal xItem As String, ByVal xValue As String)
        Dim xRow As New ListViewItem(xItem)
        xRow.SubItems.Add(xValue)
        StatsList.Items.Add(xRow)
    End Sub

    Private Shared Function Density(ByVal xValue As Double) As String
        Return xValue.ToString("0.0", CultureInfo.InvariantCulture)
    End Function

    Private Sub FillList()
        StatsList.BeginUpdate()
        StatsList.Items.Clear()

        If Data Is Nothing OrElse Data.TotalNotes = 0 Then
            AddRow(If(Japanese, "ノーツ", "Notes"), If(Japanese, "(プレイ用のノーツがありません)", "(no playable notes)"))
            StatsList.EndUpdate()
            Return
        End If

        Dim xUnit As String = If(Japanese, " ノーツ/秒", " notes/s")
        AddRow(If(Japanese, "ノーツ総数", "Total notes"),
               Data.TotalNotes.ToString(CultureInfo.InvariantCulture) & "   (" &
               If(Japanese, "通常 ", "Keys ") & Data.KeyNotes.ToString(CultureInfo.InvariantCulture) & " / " &
               If(Japanese, "スクラッチ ", "Scratch ") & Data.ScratchNotes.ToString(CultureInfo.InvariantCulture) & ")")
        AddRow(If(Japanese, "ロングノーツ", "Long notes"), Data.LongNotes.ToString(CultureInfo.InvariantCulture))
        AddRow(If(Japanese, "長さ(最初〜最後のノーツ)", "Span (first to last note)"),
               NoteAnalysisData.FormatTime(Data.LastTime - Data.FirstTime) & "   (" &
               NoteAnalysisData.FormatTime(Data.FirstTime) & " - " & NoteAnalysisData.FormatTime(Data.LastTime) & ")")
        AddRow("BPM", If(Math.Abs(Data.MaxBpm - Data.MinBpm) < 0.0001R,
                         Data.MaxBpm.ToString("0.##", CultureInfo.InvariantCulture),
                         Data.MinBpm.ToString("0.##", CultureInfo.InvariantCulture) & " - " & Data.MaxBpm.ToString("0.##", CultureInfo.InvariantCulture)))
        AddRow(If(Japanese, "平均密度", "Average density"), Density(Data.AverageDensity) & xUnit)
        AddRow(If(Japanese, "最大密度(1秒間)", "Max density (1 s)"),
               Data.MaxDensity.ToString(CultureInfo.InvariantCulture) & xUnit & "   (" & NoteAnalysisData.FormatTime(Data.MaxDensityTime) & " " & If(Japanese, "から", "from") & ")")
        AddRow(If(Japanese, "終盤密度", "Ending density"),
               Density(Data.EndDensity) & xUnit & "   (" & If(Japanese, "最後の ", "last ") & Data.EndWindow.ToString("0.#", CultureInfo.InvariantCulture) & If(Japanese, " 秒間", " s") & ")")
        AddRow(If(Japanese, "グラフの1区間", "Graph bin"), Data.BinSeconds.ToString("0.##", CultureInfo.InvariantCulture) & If(Japanese, " 秒", " s"))
        StatsList.EndUpdate()
    End Sub

    Private Sub RefreshButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles RefreshButton.Click
        RefreshData()
    End Sub

    Private Sub CloseDialogButton_Click(ByVal sender As Object, ByVal e As EventArgs) Handles CloseDialogButton.Click
        Close()
    End Sub

    Private Sub Graph_MouseMove(ByVal sender As Object, ByVal e As MouseEventArgs) Handles Graph.MouseMove
        Dim xIndex As Integer = Graph.BinAt(e.X)
        If xIndex < 0 OrElse Data Is Nothing Then Return

        Dim xStart As Double = xIndex * Data.BinSeconds
        Dim xCount As Integer = Data.BinKey(xIndex) + Data.BinScratch(xIndex)
        HoverLabel.Text = NoteAnalysisData.FormatTime(xStart) & " - " & NoteAnalysisData.FormatTime(xStart + Data.BinSeconds) & "   " &
                          xCount.ToString(CultureInfo.InvariantCulture) & If(Japanese, " ノーツ (", " notes (") &
                          Density(xCount / Data.BinSeconds) & If(Japanese, " ノーツ/秒)", " notes/s)") & "   BPM " &
                          Data.BinBpm(xIndex).ToString("0.##", CultureInfo.InvariantCulture)
    End Sub

    Private Sub Graph_MouseClick(ByVal sender As Object, ByVal e As MouseEventArgs) Handles Graph.MouseClick
        Dim xIndex As Integer = Graph.BinAt(e.X)
        If xIndex < 0 OrElse Data Is Nothing Then Return
        JumpTo(Data.BinVPosition(xIndex))
    End Sub
End Class
