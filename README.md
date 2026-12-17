# ReportSchedeSanfor

Programma VB.NET console pianificato giornalmente che invia una mail con le schede Sanfor create/modificate nel giorno precedente.

## Regole implementate
- Filtro: `stato = 0`
- Finestra temporale: `ieri 00:00` <= `datamodifica` < `oggi 00:00`
- Destinatari:
  - andrea.quadri@europizzi.it
  - lara.mazzoleri@europizzi.it
- SMTP:
  - server: `europizzi-it.mail.protection.outlook.com`
  - porta: `25`
  - mittente: `comunicazioni.finissaggio@europizzi.it`

## Colonne mail
- Scheda (Riga/Versione) con link a Sanfor.aspx
- Macchina
- Cliente
- Articolo
- Note particolari
- Utente
- Data modifica

## Configurazione
Aggiorna `App.config`:

```xml
<add name="GestionaleEP2025" connectionString="..." providerName="System.Data.SqlClient" />
