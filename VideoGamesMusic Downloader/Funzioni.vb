Imports System.IO
Imports System.Linq.Expressions
Imports System.Net
Imports System.Runtime.CompilerServices
Imports System.Text.RegularExpressions
Imports System.Threading

Module Funzioni

    Friend ReadOnly SitoBase As String = "https://downloads.khinsider.com"

    ' Global memory for WinHTTP (optimized for high performance)
    Private ReadOnly RndGlobale As New Random()
    Private UltimoUrlVisitato As String = String.Empty
    Private SessioneWinHttp As Object = Nothing

#Region " Thread "

    Private Delegate Sub InvokeThreadSafeMethodDelegate(ByVal Cnt As Control, ByVal Mtd As Expression(Of Action))
    Private Delegate Function InvokeThreadSafeFunctionDelegate(Of T)(ByVal Cnt As Control, ByVal Fnc As Expression(Of Func(Of T))) As T

    <Extension()>
    Public Sub InvocaMetodoSicuro(ByVal Cnt As Control, ByVal Mtd As Expression(Of Action))
        If (Cnt.InvokeRequired) Then
            Dim del = New InvokeThreadSafeMethodDelegate(AddressOf InvocaMetodoSicuro)
            Cnt.Invoke(del, Cnt, Mtd)
        Else
            Mtd.Compile().DynamicInvoke()
        End If
    End Sub

    <Extension()>
    Public Function InvocaFunzioneSicuro(Of T)(ByVal Cnt As Control, ByVal Fnc As Expression(Of Func(Of T))) As T
        If (Cnt.InvokeRequired) Then
            Dim del = New InvokeThreadSafeFunctionDelegate(Of T)(AddressOf InvocaFunzioneSicuro)
            Return DirectCast(Cnt.Invoke(del, Cnt, Fnc), T)
        Else
            Return DirectCast(Fnc.Compile().DynamicInvoke(), T)
        End If
    End Function

#End Region

    ''' <summary>
    ''' Enable the Double Buffer on any control that support it.
    ''' </summary>
    ''' <param name="Controllo">The control</param>
    ''' <param name="Abilita">Enable or disable</param>
    <Extension()>
    Sub DoubleBuffering(ByVal Controllo As System.Windows.Forms.Control, ByVal Abilita As Boolean)
        Dim DoubleBufferPropertyInfo = Controllo.[GetType]().GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance Or System.Reflection.BindingFlags.NonPublic)
        DoubleBufferPropertyInfo.SetValue(Controllo, Abilita, Nothing)
    End Sub

    ''' <summary>
    ''' Convert bytes (long) in human readable strings
    ''' </summary>
    ''' <param name="Valore">Bytes to convert</param>
    ''' <param name="Decimali">Number of decimals</param>
    ''' <returns>Human readable strings</returns>
    <Extension()>
    Friend Function ToSize(ByVal Valore As Long, ByVal Optional Decimali As Integer = 0) As String
        Try
            Return CDbl(Valore).ToSize(Decimali)
        Catch ex As Exception
            Return "0 Bytes"
        End Try
    End Function

    ''' <summary>
    ''' Convert bytes (Double) in human readable strings
    ''' </summary>
    ''' <param name="Valore">Bytes to convert</param>
    ''' <param name="Decimali">Number of decimals</param>
    ''' <returns>Human readable strings</returns>
    <Extension()>
    Friend Function ToSize(ByVal Valore As Double, ByVal Optional Decimali As Integer = 0) As String
        Try
            Dim SizeSuffixes() As String = {"Bytes", "KB", "MB", "GB", "TB", "PB", "EB", "ZB", "YB"}

            Dim Mag As Integer = CInt(Math.Floor(Math.Log(Valore, 1024)))
            Dim AdjustedSize = Math.Round(Valore / Math.Pow(1024, Mag), Decimali, MidpointRounding.AwayFromZero)

            Return String.Format("{0} {1}", AdjustedSize.ToString("N"), SizeSuffixes(Mag))
        Catch ex As Exception
            Return "0 Bytes"
        End Try
    End Function

    ''' <summary>
    ''' Controlla se la cartella già esiste, se no cerca di dargli un nome unico
    ''' </summary>
    ''' <param name="Dir">Cartella da controllare</param>
    ''' <returns>Nome cartella unica</returns>
    Public Function UniquePath(Dir As DirectoryInfo) As String
        Try
            Dim baseName = Dir.Name
            Dim parent = Dir.Parent?.FullName
            Dim u = baseName.LastIndexOf("_"c), n As Integer
            baseName = If(u >= 0 AndAlso Integer.TryParse(baseName.Substring(u + 1), n),
                          baseName.Substring(0, u), baseName)

            Dim cand = Dir.FullName
            While Directory.Exists(cand)
                n += 1
                cand = If(String.IsNullOrEmpty(parent),
                          $"{baseName}_{n}",
                          IO.Path.Combine(parent, $"{baseName}_{n}"))
            End While
            Return cand
        Catch ex As Exception
            Return Dir.FullName
        End Try
    End Function

    ''' <summary>
    ''' Controlla se il file già esiste, se no cerca di dargli un nome unico
    ''' </summary>
    ''' <param name="Fil">File da controllare</param>
    ''' <returns>Nome file unico</returns>
    Public Function UniqueFile(Fil As FileInfo) As String
        Try
            Dim dir = Fil.DirectoryName
            Dim name = IO.Path.GetFileNameWithoutExtension(Fil.Name)
            Dim ext = Fil.Extension
            Dim u = name.LastIndexOf("_"c), n As Integer
            Dim baseName = If(u >= 0 AndAlso Integer.TryParse(name.Substring(u + 1), n),
                              name.Substring(0, u), name)

            Dim cand = Fil.FullName
            While File.Exists(cand)
                n += 1
                cand = IO.Path.Combine(dir, $"{baseName}_{n}{ext}")
            End While
            Return cand
        Catch ex As Exception
            Return Fil.FullName
        End Try
    End Function

    ''' <summary>
    ''' Remove or replace any illegal char from a file name and or path
    ''' </summary>
    ''' <param name="StrInput">Input string</param>
    ''' <param name="Replacement">Char to replace with</param>
    ''' <returns>A legal string</returns>
    <Extension()>
    Friend Function RimuoviIllegal(StrInput As String, Optional Replacement As String = "") As String
        Dim RegexSearch As String = New String(Path.GetInvalidFileNameChars()) & New String(Path.GetInvalidPathChars())
        Dim RRR As New Regex(String.Format("[{0}]", Regex.Escape(RegexSearch)))
        Return RRR.Replace(StrInput, Replacement)
    End Function

    ''' <summary>
    ''' Check if a path is valid
    ''' </summary>
    ''' <param name="ThePath">Path to check</param>
    ''' <param name="AllowRelativePaths">Allow relative paths</param>
    ''' <returns>True if valid, false if not</returns>
    Friend Function IsValidPath(ByVal ThePath As String, ByVal Optional AllowRelativePaths As Boolean = False) As Boolean
        Dim IsValid As Boolean

        Try
            Dim FullPath As String = Path.GetFullPath(ThePath)

            If AllowRelativePaths Then
                IsValid = Path.IsPathRooted(ThePath)
            Else
                Dim Roota As String = Path.GetPathRoot(ThePath)
                IsValid = String.IsNullOrEmpty(Roota.Trim(New Char() {"\"c, "/"c})) = False
            End If
        Catch
            IsValid = False
        End Try

        Return IsValid
    End Function

    ''' <summary>
    ''' Get the HTML of a webpage
    ''' </summary>
    ''' <param name="Query">URL to get</param>
    ''' <returns>HTML in string</returns>
    Friend Function OttieniHTML(Query As String) As String
        Try
            Dim UriSito As Uri = Nothing
            If Not Uri.TryCreate(Query, UriKind.RelativeOrAbsolute, UriSito) Then Return Nothing

            ' A short pause to avoid being flagged as a bot by Cloudflare (or similar services)
            Thread.Sleep(RndGlobale.Next(300, 700))

            ' COM inizialization is required for WinHTTP to work properly. This is done only once at the start of the application
            If SessioneWinHttp Is Nothing Then
                SessioneWinHttp = CreateObject("WinHttp.WinHttpRequest.5.1")

                With SessioneWinHttp
                    ' SetTimeouts for DNS resolution (3s), Connection (5s), Send (10s), Receive (15s)
                    .SetTimeouts(3000, 5000, 10000, 15000)
                    .Option(6) = True ' Abilita i Redirect automatici

                    ' Enabling TLS 1.3 is optional, but it can improve performance and security. If the system does not support TLS 1.3, it will fallback to TLS 1.2
                    Try
                        .Option(9) = 10240
                    Catch
                        .Option(9) = 2048 ' Secure fallback to TLS 1.2
                    End Try
                End With
            End If

            With SessioneWinHttp
                .Open("GET", Query, False)

                ' Lightweight and targeted headers to bypass Cloudflare and similar services. The User-Agent is set to a common browser to avoid being flagged as a bot
                .SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:123.0) Gecko/20100101 Firefox/123.0")
                .SetRequestHeader("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8")
                .SetRequestHeader("Accept-Language", "en-US,en;q=0.5")
                .SetRequestHeader("Upgrade-Insecure-Requests", "1")

                ' Ultra-fast Referer management (strict-origin-when-cross-origin)
                If Not String.IsNullOrEmpty(UltimoUrlVisitato) Then
                    Dim uriPrecedente As New Uri(UltimoUrlVisitato)
                    If Not String.Equals(uriPrecedente.Host, UriSito.Host, StringComparison.OrdinalIgnoreCase) Then
                        .SetRequestHeader("Referer", uriPrecedente.GetLeftPart(UriPartial.Authority) & "/")
                        .SetRequestHeader("Sec-Fetch-Site", "cross-site")
                    Else
                        .SetRequestHeader("Referer", UltimoUrlVisitato)
                        .SetRequestHeader("Sec-Fetch-Site", "same-origin")
                    End If
                Else
                    .SetRequestHeader("Sec-Fetch-Site", "none")
                End If

                .SetRequestHeader("Sec-Fetch-Mode", "navigate")
                .SetRequestHeader("Sec-Fetch-User", "?1")
                .SetRequestHeader("Sec-Fetch-Dest", "document")

                ' Execeution of the request
                .Send()

                If .Status = 200 Then
                    UltimoUrlVisitato = Query
                    Return .ResponseText
                End If
            End With

            Return Nothing
        Catch ex As Exception
            ' If the connection drops or Cloudflare attempts a temporary block, destroy the instance. On the next cycle, a clean COM object will be recreated
            SessioneWinHttp = Nothing
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Get a image from URL
    ''' </summary>
    ''' <param name="Query">URL to get</param>
    ''' <returns>The image as Image</returns>
    Friend Function OttieniImmagine(Query As String) As Image
        Try
            If String.IsNullOrWhiteSpace(Query) Then Return My.Resources.mixxx_icon

            Dim ImageInBytes() As Byte = Nothing
            Dim UriSito As Uri = Nothing
            Uri.TryCreate(Query, UriKind.RelativeOrAbsolute, UriSito)

            Using WC As New WebClientWithTimeout
                WC.Headers.Add(Net.HttpRequestHeader.UserAgent, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/97.0.4692.71 Safari/537.36")
                WC.Encoding = System.Text.Encoding.UTF8
                WC.CachePolicy = New System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore)
                WC.Timeout = 10000
                WC.KeepAlive = True
                ImageInBytes = WC.DownloadDataTaskAsync(UriSito).Result
            End Using

            Dim ImageStream As New IO.MemoryStream(ImageInBytes)

            Return New Drawing.Bitmap(ImageStream)
        Catch ex As Exception
            Return My.Resources.mixxx_icon
        End Try
    End Function

    ''' <summary>
    ''' Split a file name and the extension
    ''' </summary>
    ''' <param name="FileName">Filename to split</param>
    ''' <returns>Return a KeyValuePair(Of String, String) with the name of the file and the extension</returns>
    Friend Function GetFileNameAndExtension(FileName As String) As KeyValuePair(Of String, String)
        Try
            Dim TempFileExt As String = FileName.Split("."c).Last
            Dim TempFileName As String = FileName.Remove(FileName.Length - TempFileExt.Length - 1, TempFileExt.Length + 1)

            Return New KeyValuePair(Of String, String)(TempFileName, TempFileExt)
        Catch ex As Exception
            Throw
        End Try
    End Function

    ''' <summary>
    ''' A classic WebClient but with timeout working in Async
    ''' </summary>
    Friend Class WebClientWithTimeout
        Inherits WebClient

        Friend Property Timeout As Integer = 60000
        Friend Property KeepAlive As Boolean = True

        'For sync requests
        Protected Overrides Function GetWebRequest(ByVal TheURI As Uri) As WebRequest
            Dim W = MyBase.GetWebRequest(TheURI)
            W.Timeout = Me.Timeout

            If TypeOf W Is HttpWebRequest Then
                CType(W, HttpWebRequest).KeepAlive = Me.KeepAlive
            End If

            Return W
        End Function

        'The above does not work for async requests, lets override the method
        Friend Overloads Async Function DownloadStringTaskAsync(ByVal Address As Uri) As Task(Of String)
            Return Await RunWithTimeout(MyBase.DownloadStringTaskAsync(Address))
        End Function

        Friend Overloads Async Function UploadStringTaskAsync(ByVal Address As String, ByVal TheData As String) As Task(Of String)
            Return Await RunWithTimeout(MyBase.UploadStringTaskAsync(Address, TheData))
        End Function

        Private Async Function RunWithTimeout(Of T)(ByVal Tasko As Task(Of T)) As Task(Of T)
            If Tasko Is Await Task.WhenAny(Tasko, Task.Delay(Timeout)) Then
                Return Await Tasko
            Else
                Me.CancelAsync()
                Me.Dispose()
                Throw New TimeoutException("Timeout")
            End If
        End Function

    End Class

    ''' <summary>
    ''' Song class
    ''' </summary>
    Friend Class BranoInfo
        Friend Property Titolo As String = String.Empty
        Friend Property URL As String = String.Empty

        Sub New(Titolo As String, URL As String)
            Me.Titolo = Titolo
            Me.URL = URL
        End Sub
    End Class


    ''' <summary>
    ''' Extract the songs from a HTML table
    ''' </summary>
    ''' <param name="HtmlPagina">The HTML page containing the song table</param>
    ''' <returns>A list of song information</returns>
    Friend Function EstraiBraniDaTabella(HtmlPagina As String) As List(Of BranoInfo)
        Dim Risultato As New List(Of BranoInfo)()
        Dim UrlGiaVisti As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        If String.IsNullOrWhiteSpace(HtmlPagina) Then Return Risultato

        Dim TabellaHtml As String = String.Empty

        Dim MTabella As Match = Regex.Match(HtmlPagina, "<table\b[^>]*\bid\s*=\s*[""']?songlist[""']?[^>]*>([\s\S]*?)</table>", RegexOptions.IgnoreCase)
        If MTabella.Success Then
            TabellaHtml = MTabella.Groups(1).Value
        Else
            ' Fallback: Search for a table containing "Song Name" or audio file links
            For Each M As Match In Regex.Matches(HtmlPagina, "<table\b[^>]*>([\s\S]*?)</table>", RegexOptions.IgnoreCase)
                Dim Contenuto As String = M.Groups(1).Value
                If Contenuto.IndexOf("Song Name", StringComparison.OrdinalIgnoreCase) >= 0 OrElse
               Regex.IsMatch(Contenuto, "\.(mp3|ogg|oga|flac|wav|m4a|aac|wma|opus|aiff|aif|alac|mid|midi|webm|ac3|dts|ape|wv|mka)[""']", RegexOptions.IgnoreCase) Then
                    TabellaHtml = Contenuto
                    Exit For
                End If
            Next
        End If

        If String.IsNullOrWhiteSpace(TabellaHtml) Then Return Risultato

        ' Extract individual <tr> rows
        Dim RigheMatches As MatchCollection = Regex.Matches(TabellaHtml, "<tr\b[^>]*>([\s\S]*?)</tr>", RegexOptions.IgnoreCase)

        For Each MRiga As Match In RigheMatches
            Dim RigaHtml As String = MRiga.Groups(1).Value

            ' Skip headers and footers (rows with <th>) or rows without links
            If Regex.IsMatch(RigaHtml, "<th\b", RegexOptions.IgnoreCase) OrElse
           RigaHtml.IndexOf("<a", StringComparison.OrdinalIgnoreCase) < 0 Then
                Continue For
            End If

            ' Extract <td> cell + <a> tag
            Dim CelleMatches As MatchCollection = Regex.Matches(RigaHtml, "<td\b([^>]*)>([\s\S]*?)</td>", RegexOptions.IgnoreCase)

            Dim UrlScelto As String = String.Empty
            Dim TitoloScelto As String = String.Empty
            Dim PrimoUrlRiga As String = String.Empty

            ' Helper list for the heuristic fallback: (Url, TestoPulito)
            Dim Candidati As New List(Of KeyValuePair(Of String, String))()

            For Each MCella As Match In CelleMatches
                Dim AttrTd As String = MCella.Groups(1).Value
                Dim ContenutoTd As String = MCella.Groups(2).Value

                Dim MLink As Match = Regex.Match(ContenutoTd, "<a\b([^>]*)\bhref\s*=\s*[""']([^""']+)[""']([^>]*)>([\s\S]*?)</a>", RegexOptions.IgnoreCase)
                If Not MLink.Success Then Continue For

                Dim AttrLink As String = MLink.Groups(1).Value & " " & MLink.Groups(3).Value
                Dim Href As String = System.Net.WebUtility.HtmlDecode(MLink.Groups(2).Value).Trim()
                Dim TestoGrezzo As String = MLink.Groups(4).Value

                ' Remove any inner tags (e.g., <b>, <span>, <i>) and decode HTML entities (&, ', etc.)
                Dim TestoPulito As String = Regex.Replace(TestoGrezzo, "<[^>]+>", " ")
                TestoPulito = System.Net.WebUtility.HtmlDecode(TestoPulito)
                TestoPulito = Regex.Replace(TestoPulito, "\s+", " ").Trim()

                If String.IsNullOrEmpty(PrimoUrlRiga) Then PrimoUrlRiga = Href
                Candidati.Add(New KeyValuePair(Of String, String)(Href, TestoPulito))

                ' Semantic class on <td> or <a> (e.g., "album-track-title" or "song-title")
                If Regex.IsMatch(AttrTd & " " & AttrLink, "\bclass\s*=\s*[""'][^""']*(track-title|song-title)[^""']*[""']", RegexOptions.IgnoreCase) AndAlso
               Not String.IsNullOrWhiteSpace(TestoPulito) Then
                    UrlScelto = Href
                    TitoloScelto = TestoPulito
                    Exit For
                End If
            Next

            ' Fallback if CSS classes change: Heuristic filter on row texts
            If String.IsNullOrEmpty(UrlScelto) Then
                For Each Cand As KeyValuePair(Of String, String) In Candidati
                    Dim T As String = Cand.Value
                    If String.IsNullOrWhiteSpace(T) Then Continue For

                    ' Discard durations (e.g., "1:25", "1:02:30")
                    If Regex.IsMatch(T, "^\d+:\d{2}(:\d{2})?$") Then Continue For
                    ' Discard file sizes (e.g., "0.65 MB", "420 KB")
                    If Regex.IsMatch(T, "^\d+([.,]\d+)?\s*(B|KB|MB|GB)$", RegexOptions.IgnoreCase) Then Continue For
                    ' Discard Material icon names (e.g., "get_app", "playlist_add")
                    If Regex.IsMatch(T, "^(get_app|playlist_add|play_arrow|download)$", RegexOptions.IgnoreCase) Then Continue For

                    UrlScelto = Cand.Key
                    TitoloScelto = T
                    Exit For
                Next
            End If

            ' Last-resort fallback: Extract the title from the filename in the URL
            If String.IsNullOrEmpty(UrlScelto) AndAlso Not String.IsNullOrEmpty(PrimoUrlRiga) Then
                UrlScelto = PrimoUrlRiga
                Dim NomeFileUrl As String = Uri.UnescapeDataString(PrimoUrlRiga.Split("/"c).Last())
                TitoloScelto = IO.Path.GetFileNameWithoutExtension(NomeFileUrl)
            End If

            If Not String.IsNullOrEmpty(UrlScelto) AndAlso Not UrlGiaVisti.Contains(UrlScelto) Then
                UrlGiaVisti.Add(UrlScelto)
                Risultato.Add(New BranoInfo(TitoloScelto, UrlScelto))
            End If
        Next

        Return Risultato
    End Function


    ''' <summary>
    ''' Extract the images from a HTML page containing album images
    ''' </summary>
    ''' <param name="HtmlPagina">The HTML page containing album images </param>
    ''' <returns>A list of image URLs</returns>
    Friend Function EstraiImmaginiAlbum(HtmlPagina As String) As List(Of String)
        Dim Risultato As New List(Of String)()
        Dim UrlGiaVisti As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        If String.IsNullOrWhiteSpace(HtmlPagina) Then Return Risultato

        ' Regex to match common image extensions
        Dim PatternEstensioniImg As String = "\.(jpg|jpeg|png|webp|gif|bmp|tiff|tif|svg|avif|heic|heif|ico)(?:[\?#]|$)"

        ' Isolate each <div class="...albumImage..."> block without crossing into subsequent divs/tables
        Dim DivMatches As MatchCollection = Regex.Matches(HtmlPagina, "<div\b[^>]*\bclass\s*=\s*[""'][^""']*\balbumImage\b[^""']*[""'][^>]*>([\s\S]*?)(?:</div>|(?=<div\b))", RegexOptions.IgnoreCase)

        For Each MDiv As Match In DivMatches
            Dim ContenutoDiv As String = MDiv.Groups(1).Value
            Dim UrlImmagine As String = String.Empty

            ' Full-size image inside <a href="...">
            Dim MLink As Match = Regex.Match(ContenutoDiv, "<a\b[^>]*\bhref\s*=\s*[""']([^""']+)[""'][^>]*>", RegexOptions.IgnoreCase)
            If MLink.Success Then
                Dim Href As String = System.Net.WebUtility.HtmlDecode(MLink.Groups(1).Value).Trim()
                If Regex.IsMatch(Href, PatternEstensioniImg, RegexOptions.IgnoreCase) Then
                    UrlImmagine = Href
                End If
            End If

            ' Fallback: Direct image inside <img src="..."> if <a> is missing or invalid
            If String.IsNullOrEmpty(UrlImmagine) Then
                Dim MImg As Match = Regex.Match(ContenutoDiv, "<img\b[^>]*\bsrc\s*=\s*[""']([^""']+)[""'][^>]*>", RegexOptions.IgnoreCase)
                If MImg.Success Then
                    Dim Src As String = System.Net.WebUtility.HtmlDecode(MImg.Groups(1).Value).Trim()
                    If Regex.IsMatch(Src, PatternEstensioniImg, RegexOptions.IgnoreCase) Then
                        UrlImmagine = Src
                    End If
                End If
            End If

            ' Add unique image URLs only
            If Not String.IsNullOrEmpty(UrlImmagine) AndAlso Not UrlGiaVisti.Contains(UrlImmagine) Then
                UrlGiaVisti.Add(UrlImmagine)
                Risultato.Add(UrlImmagine)
            End If
        Next

        Return Risultato
    End Function

End Module
