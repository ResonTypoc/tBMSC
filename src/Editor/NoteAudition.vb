Imports System.IO
Imports nBMSC.Editor

''' <summary>
''' ノーツのホバー表示(ファイル名)と、Alt+ドラッグでの一斉試聴。
''' </summary>
Partial Public Class MainWindow

#Region "Hover tooltip"

    Private ToolTipNoteIndex As Integer = -1
    Private ToolTipPanel As Control = Nothing

    Private Function NoteFileNameText(ByVal xNote As Note) As String
        Dim xIndex As Integer = CInt(xNote.Value \ 10000)
        If xIndex < 0 OrElse xIndex > MaxDefinition Then Return ""

        Dim xFile As String = ""
        If IsColumnSound(xNote.ColumnIndex) Then
            xFile = hWAV(xIndex)
        ElseIf IsColumnImage(xNote.ColumnIndex) Then
            xFile = hBMP(xIndex)
        Else
            Return ""
        End If

        If xFile = "" Then Return DefinitionLabel(xIndex)
        Return DefinitionLabel(xIndex) & " : " & xFile
    End Function

    Private Sub HideNoteToolTip()
        If ToolTipPanel IsNot Nothing Then
            Try
                ToolTipUniversal.Hide(ToolTipPanel)
            Catch
            End Try
        End If
        ToolTipNoteIndex = -1
        ToolTipPanel = Nothing
    End Sub

    Private Sub UpdateNoteToolTip(ByVal sender As Control, ByVal xNoteIndex As Integer, ByVal e As MouseEventArgs)
        If xNoteIndex = ToolTipNoteIndex AndAlso Object.ReferenceEquals(sender, ToolTipPanel) Then Return

        HideNoteToolTip()
        If xNoteIndex < 0 OrElse xNoteIndex > UBound(Notes) Then Return

        Dim xText As String = NoteFileNameText(Notes(xNoteIndex))
        If xText = "" Then Return

        ToolTipNoteIndex = xNoteIndex
        ToolTipPanel = sender
        ToolTipUniversal.Show(xText, sender, e.X + 16, e.Y + 22)
    End Sub

#End Region


#Region "Alt+drag audition"

    Private AuditionActive As Boolean = False
    Private AuditionLastV As Double = 0
    Private AuditionPanelIndex As Integer = 0
    Private ReadOnly AuditionPrevious As New HashSet(Of Integer)

    ''' <summary>Alt+Shift+ドラッグの範囲指定モードか。</summary>
    Private AuditionRangeMode As Boolean = False
    Private AuditionRangeStartV As Double = 0

    ''' <summary>Alt試聴でミュート中のレーン(列番号)。</summary>
    Private ReadOnly MutedColumns As New HashSet(Of Integer)

    ''' <summary>Alt試聴でソロ中のレーン。1つでもあれば、ソロのレーンだけが鳴る。</summary>
    Private ReadOnly SoloColumns As New HashSet(Of Integer)

    ''' <summary>
    ''' 列名(A1, B1など)の表示エリアをクリックしたとき、その列のミュート(通常クリック)、
    ''' またはソロ(Shift+クリック)を切り替える。切り替えたら True を返す。
    ''' </summary>
    Private Function TryToggleColumnMute(ByVal e As MouseEventArgs, ByVal xHS As Long) As Boolean
        If Not gShowC Then Return False

        Dim xLines As Integer = 1
        Dim xColumn As Integer = GetColumnAtX(e.X, CInt(xHS))
        Dim xHasName As Boolean = ColumnNames.ContainsKey(xColumn)
        If xHasName Then xLines = 2
        If e.Y >= vo.ColumnTitleFont.Height * xLines + 2 Then Return False

        If xColumn < 0 OrElse GetColumnWidth(xColumn) <= 0 OrElse Not IsColumnSound(xColumn) Then Return False

        Dim xPos As Double = e.X / gxWidth + xHS
        If xPos < nLeft(xColumn) OrElse xPos >= nLeft(xColumn) + GetColumnWidth(xColumn) Then Return False

        Dim xTarget As HashSet(Of Integer) = If(My.Computer.Keyboard.ShiftKeyDown, SoloColumns, MutedColumns)
        If Not xTarget.Remove(xColumn) Then xTarget.Add(xColumn)

        SaveWavNoteColors()
        RefreshPanelAll()
        Return True
    End Function

    ''' <summary>Alt試聴中、カーソルの時間位置に薄い線(範囲指定中は帯も)を引く。</summary>
    Private Sub DrawAuditionLine(ByVal xIndex As Integer, ByVal e1 As BufferedGraphics, ByVal xTWidth As Integer, ByVal xTHeight As Integer, ByVal xVS As Integer)
        If Not AuditionActive OrElse xIndex <> AuditionPanelIndex Then Return

        Dim xY As Integer = NoteRowToPanelHeight(AuditionLastV, xVS, xTHeight)

        If AuditionRangeMode Then
            Dim xY0 As Integer = NoteRowToPanelHeight(AuditionRangeStartV, xVS, xTHeight)
            Dim xTop As Integer = Math.Min(xY, xY0)
            Dim xBottom As Integer = Math.Max(xY, xY0)
            Using xBrush As New SolidBrush(Color.FromArgb(50, 0, 200, 255))
                e1.Graphics.FillRectangle(xBrush, 0, xTop, xTWidth, Math.Max(1, xBottom - xTop))
            End Using
            Using xPen As New Pen(Color.FromArgb(120, 0, 200, 255), 2.0F)
                e1.Graphics.DrawLine(xPen, 0, xY0, xTWidth, xY0)
            End Using
        End If

        Using xPen As New Pen(Color.FromArgb(120, 0, 200, 255), 2.0F)
            e1.Graphics.DrawLine(xPen, 0, xY, xTWidth, xY)
        End Using
    End Sub

    Private Function AuditionVPosition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer) As Double
        Return (xHeight - xVS * gxHeight - e.Y - 1) / gxHeight
    End Function

    Private Sub BeginAudition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer)
        HideNoteToolTip()
        AuditionActive = True
        AuditionPanelIndex = PanelFocus
        AuditionPrevious.Clear()
        AuditionLastV = AuditionVPosition(e, xVS, xHeight)

        ' Alt+Shift+ドラッグ: 範囲を選び、離した瞬間に範囲内をまとめて鳴らす
        AuditionRangeMode = My.Computer.Keyboard.ShiftKeyDown
        AuditionRangeStartV = AuditionLastV

        If Not AuditionRangeMode Then PlayNotesBetween(AuditionLastV, AuditionLastV)
        RefreshPanelAll()
    End Sub

    Private Sub ContinueAudition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer)
        Dim xV As Double = AuditionVPosition(e, xVS, xHeight)
        If Not AuditionRangeMode Then PlayNotesBetween(AuditionLastV, xV)
        AuditionLastV = xV
        RefreshPanelAll()
    End Sub

    Private Sub EndAudition()
        If AuditionRangeMode Then
            Dim xTol As Double = 1.0 / gxHeight
            PlayNotesInRange(Math.Min(AuditionRangeStartV, AuditionLastV) - xTol, Math.Max(AuditionRangeStartV, AuditionLastV) + xTol)
        End If

        AuditionActive = False
        AuditionRangeMode = False
        AuditionPrevious.Clear()
        RefreshPanelAll()
    End Sub

    ''' <summary>Alt試聴で鳴らす対象のノーツか(ミュート・ソロ・Ctrl+AltのBGM除外を反映)。</summary>
    Private Function IsAuditionTarget(ByVal xNote As Note) As Boolean
        If xNote.Landmine OrElse Not IsColumnSound(xNote.ColumnIndex) Then Return False
        If Not nEnabled(xNote.ColumnIndex) Then Return False

        ' Ctrl+Alt のときは BGM レーンを対象外にする
        If My.Computer.Keyboard.CtrlKeyDown AndAlso xNote.ColumnIndex >= niB Then Return False

        If MutedColumns.Contains(xNote.ColumnIndex) Then Return False
        If SoloColumns.Count > 0 AndAlso Not SoloColumns.Contains(xNote.ColumnIndex) Then Return False
        Return True
    End Function

    ''' <summary>範囲内の対象ノーツを、重ねて一斉に鳴らす(範囲指定の試聴)。</summary>
    Private Sub PlayNotesInRange(ByVal xLo As Double, ByVal xHi As Double)
        Dim xFiles As New List(Of String)
        Dim xSeen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For xI As Integer = 0 To UBound(Notes)
            Dim xNote As Note = Notes(xI)
            If xNote.VPosition < xLo OrElse xNote.VPosition > xHi Then Continue For
            If Not IsAuditionTarget(xNote) Then Continue For

            Dim xPath As String = ResolvePreviewWavPath(xNote)
            If xPath <> "" AndAlso xSeen.Add(xPath) Then xFiles.Add(xPath)
        Next

        If xFiles.Count > 0 Then Audio.PlayMany(xFiles)
    End Sub

    ''' <summary>
    ''' 2つの時間の間(カーソルの前回位置〜現在位置)にあるノーツを、重ねて一斉に鳴らす。
    ''' カーソルの真下に留まっている間は同じ音を鳴らし直さない。
    ''' </summary>
    Private Sub PlayNotesBetween(ByVal xFromV As Double, ByVal xToV As Double)
        Dim xTol As Double = 3.0 / gxHeight
        Dim xLo As Double = Math.Min(xFromV, xToV) - xTol
        Dim xHi As Double = Math.Max(xFromV, xToV) + xTol
        Dim xCursorLo As Double = xToV - xTol
        Dim xCursorHi As Double = xToV + xTol

        Dim xCurrent As New HashSet(Of Integer)
        Dim xFiles As New List(Of String)
        Dim xSeen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For xI As Integer = 0 To UBound(Notes)
            Dim xNote As Note = Notes(xI)
            If xNote.VPosition < xLo OrElse xNote.VPosition > xHi Then Continue For
            If Not IsAuditionTarget(xNote) Then Continue For

            If xNote.VPosition >= xCursorLo AndAlso xNote.VPosition <= xCursorHi Then xCurrent.Add(xI)
            If AuditionPrevious.Contains(xI) Then Continue For

            Dim xPath As String = ResolvePreviewWavPath(xNote)
            If xPath <> "" AndAlso xSeen.Add(xPath) Then xFiles.Add(xPath)
        Next

        AuditionPrevious.Clear()
        For Each xIndex As Integer In xCurrent
            AuditionPrevious.Add(xIndex)
        Next

        If xFiles.Count > 0 Then Audio.PlayMany(xFiles)
    End Sub

#End Region

End Class
