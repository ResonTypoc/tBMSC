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
    Private ReadOnly AuditionPrevious As New HashSet(Of Integer)

    Private Function AuditionVPosition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer) As Double
        Return (xHeight - xVS * gxHeight - e.Y - 1) / gxHeight
    End Function

    Private Sub BeginAudition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer)
        HideNoteToolTip()
        AuditionActive = True
        AuditionPrevious.Clear()
        AuditionLastV = AuditionVPosition(e, xVS, xHeight)
        PlayNotesBetween(AuditionLastV, AuditionLastV)
    End Sub

    Private Sub ContinueAudition(ByVal e As MouseEventArgs, ByVal xVS As Long, ByVal xHeight As Integer)
        Dim xV As Double = AuditionVPosition(e, xVS, xHeight)
        PlayNotesBetween(AuditionLastV, xV)
        AuditionLastV = xV
    End Sub

    Private Sub EndAudition()
        AuditionActive = False
        AuditionPrevious.Clear()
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
            If xNote.Landmine OrElse Not IsColumnSound(xNote.ColumnIndex) Then Continue For
            If Not nEnabled(xNote.ColumnIndex) Then Continue For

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
