Imports NVorbis
Imports CSCore
Imports CSCore.Codecs
Imports CSCore.SoundOut

Module Audio
    Dim Output As WasapiOut
    Dim Source As IWaveSource

    ' 同時再生(Alt+ドラッグの試聴)用
    Private Const MaxVoices As Integer = 48
    Private ReadOnly Voices As New List(Of KeyValuePair(Of WasapiOut, IWaveSource))
    Private _masterVolume As Single = 1.0F

    ''' <summary>エディタ内プレビューの音量(0.0-1.0)。</summary>
    Public Property MasterVolume As Single
        Get
            Return _masterVolume
        End Get
        Set(value As Single)
            _masterVolume = Math.Max(0.0F, Math.Min(1.0F, value))
            ApplyVolume(Output)
            For Each xVoice In Voices
                ApplyVolume(xVoice.Key)
            Next
        End Set
    End Property

    Private Sub ApplyVolume(ByVal xOut As WasapiOut)
        If xOut Is Nothing Then Return
        Try
            xOut.Volume = _masterVolume
        Catch
            ' 初期化前などで設定できないときは次の再生時に適用する
        End Try
    End Sub

    Private Sub PruneVoices(ByVal xAll As Boolean)
        For xI As Integer = Voices.Count - 1 To 0 Step -1
            Dim xVoice = Voices(xI)
            Dim xDone As Boolean = xAll
            Try
                If Not xDone Then xDone = (xVoice.Key.PlaybackState = PlaybackState.Stopped)
            Catch
                xDone = True
            End Try

            If Not xDone Then Continue For
            Try
                xVoice.Key.Stop()
                xVoice.Key.Dispose()
                xVoice.Value.Dispose()
            Catch
            End Try
            Voices.RemoveAt(xI)
        Next
    End Sub

    ''' <summary>複数の音を重ねて同時に鳴らす。すでに鳴っている音は止めない。</summary>
    Public Sub PlayMany(ByVal filenames As IEnumerable(Of String))
        PruneVoices(False)

        For Each xFile As String In filenames
            If Voices.Count >= MaxVoices Then Exit For
            If String.IsNullOrEmpty(xFile) Then Continue For

            Dim xFn As String = CheckFilename(xFile)
            If Not File.Exists(xFn) Then Continue For

            Try
                Dim xSrc As IWaveSource = CodecFactory.Instance.GetCodec(xFn)
                Dim xOut As New WasapiOut()
                xOut.Initialize(xSrc)
                ApplyVolume(xOut)
                xOut.Play()
                Voices.Add(New KeyValuePair(Of WasapiOut, IWaveSource)(xOut, xSrc))
            Catch
                ' 読み込めない音は飛ばす
            End Try
        Next
    End Sub

    Public Sub Initialize()
        Output = New WasapiOut()
        CodecFactory.Instance.Register("ogg", New CodecFactoryEntry(Function(s)
                                                                        Return New NVorbisSource(s).ToWaveSource()
                                                                    End Function, ".ogg"))
    End Sub

    Public Sub Finalize()
        PruneVoices(True)
        Output.Stop()
        Output.Dispose()
        Output = Nothing
    End Sub

    Public Function CheckFilename(ByVal filename As String) As String
        If File.Exists(filename) Then
            Return filename
        End If
        Dim ext = Path.GetExtension(filename)
        If String.Compare(ext, ".wav") = 0 OrElse String.Compare(ext, ".ogg") = 0 Then
            Dim wpath = Path.ChangeExtension(filename, ".flac")
            If (File.Exists(wpath)) Then
                Return wpath
            End If
        End If
        If String.Compare(ext, ".ogg") = 0 OrElse String.Compare(ext, ".flac") = 0 Then
            Dim wpath = Path.ChangeExtension(filename, ".wav")
            If (File.Exists(wpath)) Then
                Return wpath
            End If
        End If
        If String.Compare(ext, ".wav") = 0 OrElse String.Compare(ext, ".flac") = 0 Then
            Dim wpath = Path.ChangeExtension(filename, ".ogg")
            If (File.Exists(wpath)) Then
                Return wpath
            End If
        End If
        Return filename
    End Function

    Public Sub Play(ByVal filename As String)

        If Source IsNot Nothing Then
            Output.Stop()
            Source.Dispose()
            Source = Nothing
        End If

        If filename Is "" Then
            Return
        End If

        Dim fn = CheckFilename(filename)

        If Not File.Exists(fn) Then
            Return
        End If

        Source = CodecFactory.Instance.GetCodec(fn)
        Output.Initialize(Source)
        ApplyVolume(Output)
        Output.Play()
    End Sub

    Public Sub StopPlaying()
        PruneVoices(True)
        Output.Stop()
    End Sub
End Module

Class NVorbisSource
    Implements CSCore.ISampleSource
    Dim _stream As Stream
    Dim _vorbisReader As VorbisReader
    Dim _waveFormat As WaveFormat
    Dim _disposed As Boolean

    Public Sub New(stream As Stream)
        If stream Is Nothing Or Not stream.CanRead Then
            Throw New ArgumentException("stream")
        End If
        _stream = stream
        _vorbisReader = New VorbisReader(stream, Nothing)
        _waveFormat = New WaveFormat(_vorbisReader.SampleRate, 32, _vorbisReader.Channels, AudioEncoding.IeeeFloat)
    End Sub

    Public ReadOnly Property CanSeek As Boolean Implements IAudioSource.CanSeek
        Get
            Return _stream.CanSeek
        End Get
    End Property

    Public ReadOnly Property WaveFormat As WaveFormat Implements IAudioSource.WaveFormat
        Get
            Return _waveFormat
        End Get
    End Property

    Public ReadOnly Property Length As Long Implements IAudioSource.Length
        Get
            Return IIf(CanSeek, _vorbisReader.TotalTime.TotalSeconds * _waveFormat.SampleRate * _waveFormat.Channels, 0)
        End Get
    End Property

    Public Property Position As Long Implements IAudioSource.Position
        Get
            Return IIf(CanSeek, _vorbisReader.TimePosition.TotalSeconds * _vorbisReader.SampleRate * _vorbisReader.Channels, 0)
        End Get
        Set(value As Long)
            If Not CanSeek Then
                Throw New InvalidOperationException("Can't seek this stream.")
            End If
            If value < 0 Or value >= Length Then
                Throw New ArgumentOutOfRangeException("value")
            End If
            _vorbisReader.TimePosition = TimeSpan.FromSeconds(value / _vorbisReader.SampleRate / _vorbisReader.Channels)
        End Set
    End Property


    Public Function Read(buffer As Single(), offset As Integer, count As Integer) As Integer Implements ISampleSource.Read
        Return _vorbisReader.ReadSamples(buffer, offset, count)
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If Not _disposed Then
            '_vorbisReader.Dispose()
        Else
            'Throw New ObjectDisposedException("NVorbisSource")
        End If
        _disposed = True
    End Sub

End Class
