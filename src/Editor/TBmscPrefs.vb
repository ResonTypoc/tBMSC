Imports System.IO
Imports System.Globalization

''' <summary>
''' tBMSC独自の設定(音量・ノーツ色パレット・キー割り当て)。
''' %APPDATA%\tBMSC\prefs.txt に「名前=値」の行で保存する。
''' </summary>
Partial Public Class MainWindow

    Private ReadOnly TbmscPrefs As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
    Private TbmscVolumeInitializing As Boolean = False

    Private Function TbmscPrefsPath() As String
        Return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "tBMSC", "prefs.txt")
    End Function

    Private Sub LoadTbmscPrefs()
        TbmscPrefs.Clear()
        Try
            Dim xPath As String = TbmscPrefsPath()
            If Not File.Exists(xPath) Then Return

            For Each xLine As String In File.ReadAllLines(xPath)
                Dim xPos As Integer = xLine.IndexOf("="c)
                If xPos <= 0 Then Continue For
                TbmscPrefs(xLine.Substring(0, xPos).Trim()) = xLine.Substring(xPos + 1).Trim()
            Next
        Catch
            ' 読めなければ初期設定で動く
        End Try
    End Sub

    Private Sub SaveTbmscPrefs()
        Try
            Dim xPath As String = TbmscPrefsPath()
            Directory.CreateDirectory(Path.GetDirectoryName(xPath))

            Dim xLines As New List(Of String)
            For Each xPair As KeyValuePair(Of String, String) In TbmscPrefs
                xLines.Add(xPair.Key & "=" & xPair.Value)
            Next
            File.WriteAllLines(xPath, xLines)
        Catch
            ' 保存できなくても編集は続けられるようにする
        End Try
    End Sub

    Private Function TbmscPrefInt(ByVal xName As String, ByVal xDefault As Integer) As Integer
        Dim xText As String = Nothing
        Dim xValue As Integer
        If TbmscPrefs.TryGetValue(xName, xText) AndAlso
           Integer.TryParse(xText, NumberStyles.Integer, CultureInfo.InvariantCulture, xValue) Then Return xValue
        Return xDefault
    End Function

    Private Sub InitializeTbmscPrefs()
        LoadTbmscPrefs()
        InitializeTbmscVolume()

        ' WAV色の表示切り替え(色を意識して配置するとき / 単に譜面として見るときの切り替え)
        ShowWavNoteColors = TbmscPrefInt("showWavColor", 1) <> 0
        TBWavColor.Checked = ShowWavNoteColors
        TBWavColor.Text = If(IsJapaneseUi(), "WAV色", "WAV Color")
        TBWavColor.ToolTipText = If(IsJapaneseUi(),
                                    "#WAVごとのノーツ色をエディタに表示する(オフで通常の色)",
                                    "Show per-WAV note colors in the editor (off = normal lane colors)")
        AddHandler TBWavColor.Click, AddressOf TBWavColor_Click

        mnKeyBindings.Text = If(IsJapaneseUi(), "キー割り当て...", "Key Bindings...")
        AddHandler mnKeyBindings.Click, AddressOf mnKeyBindings_Click
        InitializeMarkers()
        InitializeNoteAnalysis()
        InitializeKeyBindings()
    End Sub

#Region "Volume"

    Private Sub InitializeTbmscVolume()
        Dim xVolume As Integer = Math.Max(0, Math.Min(100, TbmscPrefInt("volume", 100)))

        TbmscVolumeInitializing = True
        TBVolumeTrack.Value = xVolume
        TbmscVolumeInitializing = False

        TBVolumeLabel.Text = If(IsJapaneseUi(), "音量", "Vol")
        TBVolumeLabel.ToolTipText = If(IsJapaneseUi(), "エディタ内プレビューの音量", "Editor preview volume")
        Audio.MasterVolume = CSng(xVolume / 100.0)
        AddHandler TBVolumeTrack.ValueChanged, AddressOf TBVolumeTrack_ValueChanged
    End Sub

    Private Sub TBVolumeTrack_ValueChanged(ByVal sender As Object, ByVal e As EventArgs)
        If TbmscVolumeInitializing Then Return

        Audio.MasterVolume = CSng(TBVolumeTrack.Value / 100.0)
        TbmscPrefs("volume") = TBVolumeTrack.Value.ToString(CultureInfo.InvariantCulture)
        SaveTbmscPrefs()
    End Sub

    Private Sub TBWavColor_Click(ByVal sender As Object, ByVal e As EventArgs)
        ShowWavNoteColors = TBWavColor.Checked
        TbmscPrefs("showWavColor") = If(ShowWavNoteColors, "1", "0")
        SaveTbmscPrefs()
        RefreshPanelAll()
    End Sub

    Private Function IsJapaneseUi() As Boolean
        Return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "ja"
    End Function

#End Region

#Region "Color palette"

    Private Function DefaultNotePalette() As Integer()
        Dim xColors() As Color = {
            Color.FromArgb(160, 32, 240), Color.FromArgb(255, 220, 0), Color.FromArgb(255, 140, 0), Color.FromArgb(0, 200, 255),
            Color.FromArgb(230, 40, 40), Color.FromArgb(40, 200, 80), Color.FromArgb(40, 90, 230), Color.FromArgb(255, 120, 200),
            Color.White, Color.FromArgb(150, 150, 150), Color.FromArgb(150, 90, 40), Color.FromArgb(170, 255, 0),
            Color.FromArgb(0, 150, 140), Color.FromArgb(255, 0, 255), Color.FromArgb(200, 170, 80), Color.FromArgb(20, 20, 120)
        }

        Dim xResult(15) As Integer
        For xI As Integer = 0 To 15
            xResult(xI) = ColorTranslator.ToWin32(xColors(xI))
        Next
        Return xResult
    End Function

    Private Function LoadNotePalette() As Integer()
        Dim xResult() As Integer = DefaultNotePalette()
        Dim xText As String = Nothing
        If Not TbmscPrefs.TryGetValue("palette", xText) Then Return xResult

        Dim xParts() As String = xText.Split(","c)
        For xI As Integer = 0 To Math.Min(15, xParts.Length - 1)
            Dim xValue As Integer
            If Integer.TryParse(xParts(xI), NumberStyles.Integer, CultureInfo.InvariantCulture, xValue) Then xResult(xI) = xValue
        Next
        Return xResult
    End Function

    Private Sub SaveNotePalette(ByVal xPalette() As Integer)
        Dim xParts As New List(Of String)
        For Each xValue As Integer In xPalette
            xParts.Add(xValue.ToString(CultureInfo.InvariantCulture))
        Next
        TbmscPrefs("palette") = String.Join(",", xParts)
        SaveTbmscPrefs()
    End Sub

#End Region

#Region "Key bindings"

    Private ReadOnly KeyBindingEntries As New List(Of KeyBindingEntry)
    Private ReadOnly KeyBindingMap As New Dictionary(Of Keys, ToolStripMenuItem)

    Private Sub InitializeKeyBindings()
        KeyBindingEntries.Clear()
        CollectKeyBindingItems(mnMain.Items, "")
        LoadKeyBindingValues()
        ApplyKeyBindings()
    End Sub

    ''' <summary>保存済みの設定からキーを読み直す(初期値は収集時に控えたものを使う)。</summary>
    Private Sub LoadKeyBindingValues()
        For Each xEntry As KeyBindingEntry In KeyBindingEntries
            xEntry.CurrentKeys = xEntry.DefaultKeys
            Dim xText As String = Nothing
            Dim xValue As Integer
            If TbmscPrefs.TryGetValue("key." & xEntry.Id, xText) AndAlso
               Integer.TryParse(xText, NumberStyles.Integer, CultureInfo.InvariantCulture, xValue) Then
                xEntry.CurrentKeys = CType(xValue, Keys)
            End If
        Next
    End Sub

    Private Sub CollectKeyBindingItems(ByVal xItems As ToolStripItemCollection, ByVal xPrefix As String)
        For Each xItem As ToolStripItem In xItems
            Dim xMenu As ToolStripMenuItem = TryCast(xItem, ToolStripMenuItem)
            If xMenu Is Nothing Then Continue For

            Dim xText As String = RemoveMenuAccessKeys(xMenu.Text)
            If xText = "" Then Continue For

            If xMenu.HasDropDownItems Then
                CollectKeyBindingItems(xMenu.DropDownItems, xPrefix & xText & " > ")
            ElseIf xMenu.Name <> "" Then
                KeyBindingEntries.Add(New KeyBindingEntry With {
                    .Id = xMenu.Name,
                    .DisplayText = xPrefix & xText,
                    .DefaultKeys = xMenu.ShortcutKeys,
                    .CurrentKeys = xMenu.ShortcutKeys,
                    .Item = xMenu})
            End If
        Next
    End Sub

    Private Function KeysToText(ByVal xKeys As Keys) As String
        If xKeys = Keys.None Then Return ""
        Return (New KeysConverter()).ConvertToString(xKeys)
    End Function

    ''' <summary>割り当てを反映する。メニュー標準のショートカットは外し、自前の処理に一本化する。</summary>
    Private Sub ApplyKeyBindings()
        KeyBindingMap.Clear()

        For Each xEntry As KeyBindingEntry In KeyBindingEntries
            xEntry.Item.ShortcutKeys = Keys.None
            xEntry.Item.ShortcutKeyDisplayString = KeysToText(xEntry.CurrentKeys)
            If xEntry.CurrentKeys <> Keys.None Then KeyBindingMap(xEntry.CurrentKeys) = xEntry.Item
        Next

        UpdateToolbarShortcutTexts()
    End Sub

    Private Sub UpdateToolbarShortcutTexts()
        SetToolbarShortcutFromMenu(TBNew, mnNew)
        SetToolbarShortcutFromMenu(TBOpen, mnOpen)
        SetToolbarShortcutFromMenu(TBSave, mnSave)
        SetToolbarShortcutFromMenu(TBTimeSelect, mnTimeSelect)
        SetToolbarShortcutFromMenu(TBSelect, mnSelect)
        SetToolbarShortcutFromMenu(TBWrite, mnWrite)
        SetToolbarShortcutFromMenu(TBPlayB, mnPlayB)
        SetToolbarShortcutFromMenu(TBPlay, mnPlay)
        SetToolbarShortcutFromMenu(TBStop, mnStop)
    End Sub

    Private Sub SetToolbarShortcutFromMenu(ByVal xButton As ToolStripItem, ByVal xMenu As ToolStripMenuItem)
        If xButton Is Nothing OrElse xMenu Is Nothing Then Return

        Dim xText As String = xMenu.ShortcutKeyDisplayString
        If xText = "" Then
            xButton.ToolTipText = xButton.Text
        Else
            xButton.ToolTipText = xButton.Text & " (" & xText & ")"
        End If
    End Sub

    Private Sub SaveKeyBindings()
        For Each xEntry As KeyBindingEntry In KeyBindingEntries
            Dim xName As String = "key." & xEntry.Id
            If xEntry.CurrentKeys = xEntry.DefaultKeys Then
                TbmscPrefs.Remove(xName)
            Else
                TbmscPrefs(xName) = CInt(xEntry.CurrentKeys).ToString(CultureInfo.InvariantCulture)
            End If
        Next
        SaveTbmscPrefs()
    End Sub

    Private Sub mnKeyBindings_Click(ByVal sender As Object, ByVal e As EventArgs)
        Using xDialog As New KeyBindingsDialog(KeyBindingEntries)
            If xDialog.ShowDialog(Me) <> DialogResult.OK Then
                ' キャンセル時は保存済みの状態に戻す
                LoadKeyBindingValues()
                ApplyKeyBindings()
                Return
            End If
        End Using

        ApplyKeyBindings()
        SaveKeyBindings()
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, ByVal keyData As Keys) As Boolean
        Dim xMenu As ToolStripMenuItem = Nothing
        If KeyBindingMap.Count > 0 AndAlso KeyBindingMap.TryGetValue(keyData, xMenu) Then
            If CanRunKeyBinding(keyData) AndAlso xMenu.Enabled Then
                xMenu.PerformClick()
                Return True
            End If
        End If

        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    ''' <summary>文字入力中は、Ctrl/Altや機能キーの付かないキーを横取りしない。</summary>
    Private Function CanRunKeyBinding(ByVal keyData As Keys) As Boolean
        Dim xCode As Keys = keyData And Keys.KeyCode
        Dim xModified As Boolean = (keyData And (Keys.Control Or Keys.Alt)) <> Keys.None
        Dim xFunction As Boolean = xCode >= Keys.F1 AndAlso xCode <= Keys.F24
        If xModified OrElse xFunction Then Return True

        Return Not HasFocusedTextInput(Me)
    End Function

#End Region

End Class
