Option Strict On
Option Explicit On

Imports System
Imports System.Collections.Generic
Imports System.Configuration
Imports System.Data
Imports System.Data.SqlClient
Imports System.Diagnostics
Imports System.Net
Imports System.Net.Mail
Imports System.Text

Module Program

    Private Const SmtpServer As String = "europizzi-it.mail.protection.outlook.com"
    Private Const SmtpPort As Integer = 25
    Private Const FromEmail As String = "comunicazioni.finissaggio@europizzi.it"
    Private Const FromName As String = "Comunicazione Interna"
    Private Const BaseUrlGestionale As String = "http://gestionaleep:86"

    Private ReadOnly Destinatari As String() = {
        "andrea.quadri@europizzi.it",
        "lara.mazzoleri@europizzi.it"
    }

    Sub Main()
        Try
            Dim oggi As DateTime = DateTime.Now.Date
            Dim inizio As DateTime = oggi.AddDays(-1)   ' ieri 00:00
            Dim fine As DateTime = oggi                 ' oggi 00:00

            Dim righe As List(Of SchedaRamRow) = LeggiSchedeRam(inizio, fine)
            Dim html As String = GeneraHtml(righe, inizio, fine)

            InviaMail(html, inizio, fine, righe.Count)
        Catch ex As Exception
            Try
                EventLog.WriteEntry("Application", "[ReportSchedeRam] Errore: " & ex.ToString(), EventLogEntryType.Error)
            Catch
            End Try
        End Try
    End Sub

    Private Function ConnectionString() As String
        Return ConfigurationManager.ConnectionStrings("GestionaleEP2025").ConnectionString
    End Function

    Private Function S(v As Object) As String
        If v Is Nothing OrElse Convert.IsDBNull(v) Then Return String.Empty
        Return Convert.ToString(v)
    End Function

    Private Function LeggiSchedeRam(inizio As DateTime, fine As DateTime) As List(Of SchedaRamRow)
        Dim result As New List(Of SchedaRamRow)()

        Dim q As String =
            "SELECT [Riga], [Versione], [NomeMacchina], [ANARAGSOC], [TESARTDES], " &
            "       [Codice Bagno], [Codice Bagno2], [Note particolari], [datamodifica], [utente] " &
            "FROM [SchedeRam(NomeClienteArticoloStato)] " &
            "WHERE [stato] = 0 " &
            "  AND [datamodifica] >= @Dal " &
            "  AND [datamodifica] <  @Al " &
            "ORDER BY [datamodifica], [Riga], [Versione]"

        Using con As New SqlConnection(ConnectionString())
            con.Open()
            Using cmd As New SqlCommand(q, con)
                cmd.Parameters.Add("@Dal", SqlDbType.DateTime2).Value = inizio
                cmd.Parameters.Add("@Al", SqlDbType.DateTime2).Value = fine

                Using rd As SqlDataReader = cmd.ExecuteReader()
                    While rd.Read()
                        Dim r As New SchedaRamRow() With {
                            .Riga = If(Convert.IsDBNull(rd("Riga")), 0, Convert.ToInt32(rd("Riga"))),
                            .Versione = If(Convert.IsDBNull(rd("Versione")), 0, Convert.ToInt32(rd("Versione"))),
                            .Macchina = S(rd("NomeMacchina")),
                            .Cliente = S(rd("ANARAGSOC")),
                            .Articolo = S(rd("TESARTDES")),
                            .Bagno1 = S(rd("Codice Bagno")),
                            .Bagno2 = S(rd("Codice Bagno2")),
                            .NoteParticolari = S(rd("Note particolari")),
                            .Utente = S(rd("utente"))
                        }

                        If Not Convert.IsDBNull(rd("datamodifica")) Then
                            r.DataModifica = Convert.ToDateTime(rd("datamodifica"))
                        End If

                        result.Add(r)
                    End While
                End Using
            End Using
        End Using

        Return result
    End Function

    Private Function GeneraHtml(righe As List(Of SchedaRamRow), inizio As DateTime, fine As DateTime) As String
        Dim sb As New StringBuilder()

        sb.AppendLine("<!DOCTYPE html>")
        sb.AppendLine("<html><head><meta charset='utf-8'>")
        sb.AppendLine("<style>")
        sb.AppendLine("body { font-family: Arial, sans-serif; color: #333; margin: 20px; }")
        sb.AppendLine("h2 { color: #2c3e50; border-bottom: 2px solid #3498db; padding-bottom: 10px; }")
        sb.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; }")
        sb.AppendLine("th { background-color: #3498db; color: white; padding: 8px; text-align: left; border: 1px solid #2980b9; font-size: 12px; }")
        sb.AppendLine("td { padding: 8px; border: 1px solid #ddd; font-size: 12px; vertical-align: top; }")
        sb.AppendLine("</style></head><body>")

        sb.AppendLine("<h2>Report Schede RAM</h2>")
        sb.AppendLine($"<p>Periodo: dal {inizio:dd/MM/yyyy HH:mm} al {fine:dd/MM/yyyy HH:mm} - schede: {righe.Count}</p>")

        If righe.Count = 0 Then
            sb.AppendLine("<p><strong>Nessuna scheda RAM creata/modificata nel periodo.</strong></p>")
        Else
            sb.AppendLine("<table>")
            sb.AppendLine("<tr><th>Scheda</th><th>Macchina</th><th>Cliente</th><th>Articolo</th><th>Bagno 1</th><th>Bagno 2</th><th>Note particolari</th><th>Utente</th><th>Data modifica</th></tr>")

            For Each r In righe

                ' 16.12.2026 cambiata la funzione del bottone APRI. ora apre tutte le schede ram dell'articolo del cliente, non più la singola scheda ram
                'Dim link As String = $"{BaseUrlGestionale}/Finissaggio/PopUpSchedaRamSR.aspx?id={r.Riga}&sub={r.Versione}"
                Dim link As String = $"{BaseUrlGestionale}/Finissaggio/Ram.aspx?cliente={r.Cliente}&articolo={r.Articolo}"


                Dim scheda As String = $"{r.Riga}/{r.Versione}"

                sb.AppendLine("<tr>")
                sb.AppendLine($"<td><a href='{link}'>{Enc(scheda)}</a></td>")
                sb.AppendLine($"<td>{Enc(r.Macchina)}</td>")
                sb.AppendLine($"<td>{Enc(r.Cliente)}</td>")
                sb.AppendLine($"<td>{Enc(r.Articolo)}</td>")
                sb.AppendLine($"<td>{Enc(r.Bagno1)}</td>")
                sb.AppendLine($"<td>{Enc(r.Bagno2)}</td>")
                sb.AppendLine($"<td>{Enc(r.NoteParticolari)}</td>")
                sb.AppendLine($"<td>{Enc(r.Utente)}</td>")
                sb.AppendLine($"<td>{r.DataModifica:dd/MM/yyyy HH:mm}</td>")
                sb.AppendLine("</tr>")
            Next

            sb.AppendLine("</table>")
        End If

        sb.AppendLine("<div style='margin-top:20px; font-size:11px; color:#777;'>")
        sb.AppendLine("<p>Questo è un report automatico generato dal sistema.</p>")
        sb.AppendLine($"<p>Generato il: {DateTime.Now:dd/MM/yyyy HH:mm:ss}</p>")
        sb.AppendLine("</div>")

        sb.AppendLine("</body></html>")
        Return sb.ToString()
    End Function

    Private Function Enc(text As String) As String
        Return WebUtility.HtmlEncode(If(text, String.Empty))
    End Function

    Private Sub InviaMail(html As String, inizio As DateTime, fine As DateTime, count As Integer)
        Using client As New SmtpClient(SmtpServer, SmtpPort)
            client.UseDefaultCredentials = False
            client.DeliveryMethod = SmtpDeliveryMethod.Network

            Using msg As New MailMessage()
                msg.From = New MailAddress(FromEmail, FromName)
                For Each d As String In Destinatari
                    msg.To.Add(New MailAddress(d))
                Next

                msg.Subject = $"Schede RAM create/modificate - {inizio:dd/MM/yyyy} ({count})"
                msg.IsBodyHtml = True
                msg.Body = html

                client.Send(msg)
            End Using
        End Using
    End Sub

End Module

Public Class SchedaRamRow
    Public Property Riga As Integer
    Public Property Versione As Integer
    Public Property Macchina As String
    Public Property Cliente As String
    Public Property Articolo As String
    Public Property Bagno1 As String
    Public Property Bagno2 As String
    Public Property NoteParticolari As String
    Public Property Utente As String
    Public Property DataModifica As DateTime
End Class