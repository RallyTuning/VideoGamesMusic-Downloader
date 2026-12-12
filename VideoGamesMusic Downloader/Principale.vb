Imports System.ComponentModel
Imports System.IO
Imports System.Net
Imports System.Text.RegularExpressions

Public Class Principale

    Dim Velocità As String
    Private ByteIn As Long

#Region " Handles "

    Private Sub Principale_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Me.Icon = My.Resources.Papirus_Team_Papirus_Apps_Mixxx
            Me.Text = My.Application.Info.ProductName & "  v" & My.Application.Info.Version.Major

            Lsv_Risultati.DoubleBuffering(True)

            Pb_Album.DoubleBuffering(True)
            Pb_Canzone.DoubleBuffering(True)
            Pb_Download.DoubleBuffering(True)

            Lbl_Album.DoubleBuffering(True)
            Lbl_Canzone.DoubleBuffering(True)
            Lbl_Download.DoubleBuffering(True)
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Async Sub Principale_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        Try
            Await AvviaRicerca(True)
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Async Sub Btn_Cerca_Click(sender As Object, e As EventArgs) Handles Btn_Cerca.Click
        Try
            Await AvviaRicerca(False)
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Btn_SalvaIn_Click(sender As Object, e As EventArgs) Handles Btn_SalvaIn.Click
        Try
            Using FBD = New FolderBrowserDialog
                FBD.Description = "Select where to save the soundtracks"
                FBD.ShowNewFolderButton = True

                If FBD.ShowDialog(Me) = DialogResult.OK Then
                    Txt_SalvaIn.Text = FBD.SelectedPath
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Chk_Seleziona_CheckedChanged(sender As Object, e As EventArgs) Handles Chk_Seleziona.CheckedChanged
        Try
            For Each Itm As ListViewItem In Lsv_Risultati.Items
                Itm.Checked = Chk_Seleziona.Checked
            Next
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Txt_Cerca_KeyDown(sender As Object, e As KeyEventArgs) Handles Txt_Cerca.KeyDown, Txt_SalvaIn.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            Btn_Cerca.PerformClick()
        End If
    End Sub

    Private Sub Txt_SalvaIn_TextChanged(sender As Object, e As EventArgs) Handles Txt_SalvaIn.TextChanged
        Btn_Scarica.Enabled = Not String.IsNullOrWhiteSpace(Txt_SalvaIn.Text)
    End Sub

    Private Async Sub Btn_Scarica_Click(sender As Object, e As EventArgs) Handles Btn_Scarica.Click
        Try
            If Not IsValidPath(Txt_SalvaIn.Text.Trim) Then
                MessageBox.Show("Invalid save directory!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                Exit Sub
            End If

            If Lsv_Risultati.CheckedItems.Count = 0 Then
                MessageBox.Show("Select something to download!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                Exit Sub
            End If

            Await AvviaEstrazione()
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Lnk_Info_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles Lnk_Info.LinkClicked
        If MessageBox.Show(String.Format("{1}{0}{2}{0}{0}{3}{0}{4}{0}{0}{5}{0}{0}{6}", Environment.NewLine, "Made with ♥ by Gianluigi Capozzoli",
                                         "www.disactive.com - www.capozzoli.me",
                                         "Suondtrack by downloads.khinsider.com",
                                         "Thanks them for the songs and me for the automation :P",
                                         "MIT License

Copyright (c) 2022-" & Year(DateTime.Now) & " Gianluigi Capozzoli

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the 'Software'), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED 'AS IS', WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.",
                                         "Would you visit the GitHub page?"),
                           "About this shit...", MessageBoxButtons.YesNo, MessageBoxIcon.Information) = DialogResult.Yes Then
            Process.Start("https://github.com/RallyTuning/VideoGamesMusic-Downloader")
        End If
    End Sub

#End Region


#Region " Subs "

    Private Sub Spengi(SpengiIcosi As Boolean)
        Txt_Cerca.InvocaMetodoSicuro(Sub() Txt_Cerca.Enabled = Not SpengiIcosi)
        Txt_SalvaIn.InvocaMetodoSicuro(Sub() Txt_SalvaIn.Enabled = Not SpengiIcosi)
        Btn_Cerca.InvocaMetodoSicuro(Sub() Btn_Cerca.Enabled = Not SpengiIcosi)
        Btn_Scarica.InvocaMetodoSicuro(Sub() Btn_Scarica.Enabled = Not SpengiIcosi)
        Btn_SalvaIn.InvocaMetodoSicuro(Sub() Btn_SalvaIn.Enabled = Not SpengiIcosi)
        Lsv_Risultati.InvocaMetodoSicuro(Sub() Lsv_Risultati.Enabled = Not SpengiIcosi)
        Chk_Seleziona.InvocaMetodoSicuro(Sub() Chk_Seleziona.Enabled = Not SpengiIcosi)

        Pb_Album.InvocaMetodoSicuro(Sub() Pb_Album.Value = 0)
        Pb_Canzone.InvocaMetodoSicuro(Sub() Pb_Canzone.Value = 0)
        Pb_Download.InvocaMetodoSicuro(Sub() Pb_Download.Value = 0)
    End Sub

    Async Function AvviaRicerca(Home As Boolean) As Task
        Await Task.Run(Sub()
                           Try
                               Spengi(True)

                               Lsv_Risultati.InvocaMetodoSicuro(Sub() Lsv_Risultati.Items.Clear())

                               Dim Qry As String
                               If Home Then
                                   Qry = SitoBase
                               Else
                                   Qry = SitoBase & "/search?search=" & Txt_Cerca.Text.Trim
                               End If

                               Dim HTMLRicerca As String = OttieniHTML(Qry)

                               If String.IsNullOrWhiteSpace(HTMLRicerca) Then
                                   MessageBox.Show("Unable to get informations", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                                   Exit Sub
                               End If

                               Dim Corpo As String = Regex.Match(HTMLRicerca, "table.*?albumList([\s\S]*?)<\/table>").Value
                               Dim RowLst As MatchCollection = Regex.Matches(Corpo, "<tr>([\s\S]*?)<\/tr>")

                               Dim ImgLstBoh As New ImageList With {.ColorDepth = ColorDepth.Depth32Bit, .ImageSize = New Drawing.Size(100, 100)}
                               Lsv_Risultati.InvocaMetodoSicuro(Sub() Lsv_Risultati.LargeImageList = ImgLstBoh)

                               Lbl_Risultati.InvocaMetodoSicuro(Sub() Lbl_Risultati.Text = "Search results (" & RowLst.Count - 1 & ")")

                               For M As Integer = 1 To RowLst.Count - 1
                                   Dim RawImg As String = Regex.Match(RowLst(M).Value, "<td.*?albumIcon.*?img src.*?""([\s\S]*?)""").Groups(1).Value.Trim
                                   Dim RawLink As String = Regex.Match(RowLst(M).Value, "<td.*?albumIcon.*?a href.*?""([\s\S]*?)""").Groups(1).Value.Trim
                                   Dim RawNome As String = Regex.Matches(RowLst(M).Value, "a href.*?"">([\s\S]*?)<\/a>")(1).Groups(1).Value.Trim 'Yes, Matches

                                   Dim AlbumImg As Image = OttieniImmagine(RawImg.Replace("vgmdownloads", "vgmsite").Replace("thumbs_small", "thumbs"))

                                   Lsv_Risultati.InvocaMetodoSicuro(Sub() ImgLstBoh.Images.Add(AlbumImg))

                                   Dim Itm As New ListViewItem(RawNome)
                                   Itm.SubItems.Add(RawLink)
                                   Itm.ImageIndex = ImgLstBoh.Images.Count - 1

                                   Lsv_Risultati.InvocaMetodoSicuro(Sub() Lsv_Risultati.Items.Add(Itm))
                               Next

                           Catch ex As Exception
                               MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                           Finally
                               Spengi(False)
                           End Try
                       End Sub)
    End Function

    Async Function AvviaEstrazione() As Task
        Await Task.Run(Sub()
                           Try
                               Spengi(True)

                               Dim SalvaIn As String = Txt_SalvaIn.Text.Trim
                               If Not IO.Directory.Exists(SalvaIn) Then IO.Directory.CreateDirectory(SalvaIn)

                               Pb_Album.InvocaMetodoSicuro(Sub() Pb_Album.Maximum = Lsv_Risultati.CheckedItems.Count)

                               For S As Integer = 0 To Lsv_Risultati.InvocaFunzioneSicuro(Function() Lsv_Risultati.CheckedItems.Count - 1)

                                   Dim CreaUnaVariabileLocaleMah As Integer = S
                                   Dim SelItem As ListViewItem = Lsv_Risultati.InvocaFunzioneSicuro(Function() Lsv_Risultati.CheckedItems(CreaUnaVariabileLocaleMah))

                                   Lbl_Album.InvocaMetodoSicuro(Sub() Lbl_Album.Text =
                                                                    String.Format("[{0} / {1}] {2}", CreaUnaVariabileLocaleMah + 1, Lsv_Risultati.CheckedItems.Count, SelItem.Text))

                                   Dim HTMLPagina As String = OttieniHTML(SitoBase & SelItem.SubItems(1).Text)

                                   If String.IsNullOrWhiteSpace(HTMLPagina) Then
                                       MessageBox.Show("Unable to get informations", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                                       Exit Sub
                                   End If

                                   Dim AlbumImages As List(Of String) = EstraiImmaginiAlbum(HTMLPagina)

                                   Dim Tabella As String = Regex.Matches(HTMLPagina, "table.*?songlist.*?>([\s\S]*?)<\/table>")(0).Value

                                   Dim BraniTrovati As List(Of BranoInfo) = EstraiBraniDaTabella(HTMLPagina)
                                   Dim ClearPath As String = SalvaIn

                                   Pb_Canzone.InvocaMetodoSicuro(Sub() Pb_Canzone.Maximum = BraniTrovati.Count)

                                   For M As Integer = 0 To BraniTrovati.Count - 1

                                       Dim CreaUnaVariabileLocaleMahIlRitorno As Integer = M
                                       Dim BranoCorrente As BranoInfo = BraniTrovati(M)

                                       ' Deal with both (/game-soundtracks/...) and absolute URL (https://...)
                                       Dim urlPaginaCanzone As String = If(BranoCorrente.URL.StartsWith("http", StringComparison.OrdinalIgnoreCase),
                                            BranoCorrente.URL,
                                            SitoBase.TrimEnd("/"c) & "/" & BranoCorrente.URL.TrimStart("/"c))

                                       Dim HTMLSong As String = OttieniHTML(urlPaginaCanzone)

                                       If String.IsNullOrWhiteSpace(HTMLSong) Then
                                           MessageBox.Show("Unable to get informations", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
                                           Exit Sub
                                       End If

                                       Dim AlbumName As String = Regex.Match(HTMLSong, "Album name.*?>([\s\S]*?)<", RegexOptions.IgnoreCase).Groups(1).Value
                                       AlbumName = System.Net.WebUtility.HtmlDecode(AlbumName).Trim()
                                       If String.IsNullOrWhiteSpace(AlbumName) Then
                                           AlbumName = If(Not String.IsNullOrWhiteSpace(SelItem.Text), SelItem.Text.Trim(), "Unknown album")
                                       End If

                                       ClearPath = Path.Combine(SalvaIn, AlbumName.RimuoviIllegal("_"))

                                       Dim SongLinks = Regex.Matches(HTMLSong, "<a\b[^>]*\bhref\s*=\s*[""']([^""']+\.(?:mp3|ogg|flac|m4a|wav))[""'][^>]*>", RegexOptions.IgnoreCase)

                                       For Each SongMatch As Match In SongLinks
                                           Dim urlFileAudio As String = System.Net.WebUtility.HtmlDecode(SongMatch.Groups(1).Value).Trim()

                                           Dim SongName As String = Regex.Match(HTMLSong, "Song name.*?>([\s\S]*?)<", RegexOptions.IgnoreCase).Groups(1).Value
                                           SongName = System.Net.WebUtility.HtmlDecode(SongName).Trim()

                                           If String.IsNullOrWhiteSpace(SongName) Then
                                               SongName = If(Not String.IsNullOrWhiteSpace(BranoCorrente.Titolo), BranoCorrente.Titolo, "Unknown title")
                                           End If

                                           Dim sTemp As String = urlFileAudio.Split("."c).Last()
                                           If Not SongName.EndsWith("." & sTemp, StringComparison.OrdinalIgnoreCase) Then
                                               SongName &= "." & sTemp
                                           End If

                                           If (Not SongName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) AndAlso Not Chk_IncludeAll.Checked) Then
                                               Continue For
                                           End If

                                           Lbl_Canzone.InvocaMetodoSicuro(Sub() Lbl_Canzone.Text =
                                           String.Format("[{0} / {1}] {2}", CreaUnaVariabileLocaleMahIlRitorno + 1, BraniTrovati.Count, SongName))

                                           If Not IO.Directory.Exists(ClearPath) Then Directory.CreateDirectory(ClearPath)

                                           Dim ClearSongName As String = SongName.RimuoviIllegal("_")

                                           ClearSongName = UniqueFile(New FileInfo(Path.Combine(ClearPath, $"{CreaUnaVariabileLocaleMahIlRitorno + 1}. {ClearSongName}")))

                                           AvviaDownload(urlFileAudio, ClearSongName).Wait()
                                       Next


                                       Pb_Canzone.InvocaMetodoSicuro(Sub() Pb_Canzone.Value = CreaUnaVariabileLocaleMahIlRitorno + 1)
                                   Next


                                   'Download cover
                                   If AlbumImages.Count > 0 Then
                                       Try
                                           If Not IO.Directory.Exists(ClearPath) Then Directory.CreateDirectory(ClearPath)

                                           For Each UrlImmagine As String In AlbumImages
                                               ' Extract clean filename (strip query string, decode %20/%C3%97, sanitize invalid chars)
                                               Dim NomeFileGrezzo As String = UrlImmagine.Split("?"c)(0).Split("/"c).Last()
                                               Dim NomeFilePulito As String = Uri.UnescapeDataString(NomeFileGrezzo).RimuoviIllegal("_")

                                               If String.IsNullOrWhiteSpace(NomeFilePulito) Then NomeFilePulito = "cover.jpg"

                                               Dim PercorsoCompleto As String = UniqueFile(New FileInfo(Path.Combine(ClearPath, NomeFilePulito)))
                                               AvviaDownload(UrlImmagine, PercorsoCompleto).Wait()
                                           Next
                                       Catch Ex As Exception
                                           MessageBox.Show(Ex.Message, "Error download images", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                       End Try
                                   End If


                                   Pb_Album.InvocaMetodoSicuro(Sub() Pb_Album.Value = CreaUnaVariabileLocaleMah + 1)
                               Next

                               MessageBox.Show("All done!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information)

                               'Here not in the Finally because I want to see the last status before clearing it
                               Lbl_Download.InvocaMetodoSicuro(Sub() Lbl_Album.Text = String.Empty)
                               Lbl_Canzone.InvocaMetodoSicuro(Sub() Lbl_Canzone.Text = String.Empty)
                               Lbl_Download.InvocaMetodoSicuro(Sub() Lbl_Download.Text = String.Empty)
                           Catch ex As Exception
                               MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                           Finally
                               Spengi(False)
                           End Try
                       End Sub)
    End Function

    Private Sub TimerVelocità_Tick(sender As Object, e As EventArgs) Handles TimerVelocità.Tick
        Try
            If SW.IsRunning Then
                Velocità = (ByteIn / SW.Elapsed.TotalSeconds).ToSize(2) & "/s"
            Else
                Velocità = ""
            End If
        Catch ex As Exception
            Velocità = ""
        End Try
    End Sub

#End Region


#Region " Downloader "

    Dim TCS As TaskCompletionSource(Of Boolean)
    ReadOnly SW As New Stopwatch

    Private Sub Cliente_DownloadProgressChanged(ByVal sender As Object, ByVal e As DownloadProgressChangedEventArgs)
        Try
            ByteIn = e.BytesReceived
            Pb_Download.InvocaMetodoSicuro(Sub() Pb_Download.Value = e.ProgressPercentage)
            Lbl_Download.InvocaMetodoSicuro(Sub() Lbl_Download.Text = String.Format("Download... {0} / {1} @ {2}",
                                                                                    e.BytesReceived.ToSize(2),
                                                                                    e.TotalBytesToReceive.ToSize(2),
                                                                                    Velocità))
        Catch
        End Try
    End Sub

    Private Sub Cliente_DownloadFileCompleted(ByVal sender As Object, ByVal e As AsyncCompletedEventArgs)
        SW.Reset()
        ByteIn = 0
        TCS.SetResult(True)
        Pb_Download.InvocaMetodoSicuro(Sub() Pb_Download.Value = 0)
        Lbl_Download.InvocaMetodoSicuro(Sub() Lbl_Download.Text = "Loading...")
    End Sub

    Private Async Function AvviaDownload(TheLink As String, TheName As String) As Task
        Try
            SW.Start()

            Using Cliente As New WebClient
                AddHandler Cliente.DownloadProgressChanged, AddressOf Cliente_DownloadProgressChanged
                AddHandler Cliente.DownloadFileCompleted, AddressOf Cliente_DownloadFileCompleted

                TCS = New TaskCompletionSource(Of Boolean)

                Cliente.DownloadFileAsync(New Uri(TheLink), TheName)
                Await TCS.Task
            End Using
        Catch ex As Exception
            MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            TCS = Nothing
        End Try
    End Function

#End Region

End Class
