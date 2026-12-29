# IdentityRbacCore

[English](README.md) | **Italiano**

Base per applicazioni ASP.NET Core MVC con accesso basato sui ruoli (RBAC): utenti, ruoli e privilegi gestiti con ASP.NET Core Identity ed Entity Framework Core su SQL Server.

È la versione per .NET 10 e Bootstrap 5 di [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) (ASP.NET MVC 5, .NET Framework).

Il repository contiene un solo progetto web: le pagine di accesso e registrazione, il profilo dell'utente, le pagine di amministrazione di privilegi, gruppi e utenti, e una tabella di esempio (`Articolo`) le cui pagine sono protette dai privilegi. Contiene anche uno script che prova il sito in esecuzione.

Un utente appartiene a uno o più **ruoli** (qui chiamati *gruppi*); ogni ruolo raccoglie dei **privilegi**; ogni azione di un controller dichiara quale privilegio serve per eseguirla.

![Pagina iniziale](docs/img/home.png)

Il cuore del progetto è la pagina in cui si scelgono i privilegi concessi da un gruppo:

![Modifica di un gruppo: si scelgono i privilegi che il gruppo concede](docs/img/gruppo-modifica.png)

## Le versioni di questo progetto

La stessa applicazione esiste in cinque repository.

| Repository | Server | Interfaccia |
| --- | --- | --- |
| [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) | ASP.NET MVC 5, .NET Framework 4.8 | Viste Razor, Bootstrap 3 |
| **IdentityRbacCore** (questo) | ASP.NET Core MVC, .NET 10 | Viste Razor, Bootstrap 5 |
| [IdentityRbacAngular](https://github.com/gianjey/IdentityRbacAngular) | Minimal API ASP.NET Core, .NET 10 | Client Angular, Bootstrap 5 |
| [IdentityRbacReact](https://github.com/gianjey/IdentityRbacReact) | Minimal API ASP.NET Core, .NET 10 | Client React, Bootstrap 5 |
| [IdentityRbacVue](https://github.com/gianjey/IdentityRbacVue) | Minimal API ASP.NET Core, .NET 10 | Client Vue, Bootstrap 5 |

## Come sono chiamate le cose

Identity conosce solo utenti e "role". Il progetto usa i role di Identity come privilegi e aggiunge sopra il livello dei gruppi:

| Concetto | Nel codice e nel database | Esempio |
| --- | --- | --- |
| Privilegio | Role di Identity, tabella `AspNetRoles` | `Articolo_Edit` |
| Ruolo | Gruppo, tabella `ApplicationGroups` | `Redattori` |
| Privilegi di un ruolo | `ApplicationGroupRoles` | `Redattori` → `Articolo_Read`, `Articolo_Create`, `Articolo_Edit` |
| Ruoli di un utente | `ApplicationUserGroups` | Mario → `Redattori` |
| Privilegi effettivi di un utente | `AspNetUserRoles`, calcolata dal programma | Mario → i tre privilegi sopra |

Le due tabelle di collegamento hanno la chiave esterna con cancellazione a cascata sia verso il gruppo sia verso il privilegio o l'utente: cancellando uno di questi il database toglie da solo i collegamenti.

## Come funziona

1. L'amministratore crea i privilegi (`RolesAdmin`), li raggruppa in gruppi (`GroupsAdmin`) e assegna i gruppi agli utenti (`UsersAdmin`).
2. A ogni modifica `ApplicationGroupManager` ricalcola i privilegi dell'utente come unione dei privilegi di tutti i suoi gruppi. I privilegi non si assegnano mai direttamente a un utente.
3. I controller chiedono il privilegio con l'attributo `[Authorize(Roles = "...")]`:

```csharp
[Authorize]
public class ArticoloController : Controller
{
    [Authorize(Roles = "Admin,Articolo_Read")]   // basta uno dei due privilegi
    public async Task<IActionResult> Index(...)

    [Authorize(Roles = "Articolo_Edit")]
    public async Task<IActionResult> Edit(int? id)
}
```

4. Chi non ha fatto l'accesso viene mandato alla pagina di login; chi l'ha fatto ma non ha il privilegio riceve **403**.
5. A ogni richiesta l'utente collegato e i suoi privilegi vengono riletti dal database. Un privilegio tolto smette di valere subito, anche per chi è già collegato; un utente cancellato o che ha cambiato password viene scollegato dalle altre sessioni. L'intervallo si regola con `Identity:RefreshSeconds` (0 = a ogni richiesta, costa qualche query in più per pagina).

Il menu mostra solo le voci permesse. Qui un utente del gruppo `Redattori`, senza le pagine di amministrazione:

![Elenco degli articoli visto da un redattore](docs/img/articoli-redattore.png)

Con il privilegio `Articolo_Edit` lo stesso utente può modificare un articolo:

![Modifica di un articolo](docs/img/articolo-modifica.png)

Ogni utente vede nel proprio profilo i gruppi a cui appartiene e i privilegi che ne derivano:

![Profilo dell'utente con gruppi e privilegi](docs/img/profilo.png)

### Proteggere un nuovo controller

1. Scegliere i nomi dei privilegi, ad esempio `Fattura_Read` e `Fattura_Edit`, e metterli negli attributi `[Authorize(Roles = "...")]` delle azioni.
2. Creare gli stessi privilegi dalla pagina `RolesAdmin`.
3. Aggiungerli a uno o più gruppi dalla pagina `GroupsAdmin`.

## Le pagine di amministrazione

Sono riservate a chi ha il privilegio `Admin`.

| Privilegi | Gruppi |
| --- | --- |
| ![Elenco dei privilegi](docs/img/privilegi.png) | ![Elenco dei gruppi](docs/img/gruppi.png) |

| Utenti | Dettaglio di un gruppo |
| --- | --- |
| ![Elenco degli utenti](docs/img/utenti.png) | ![Dettaglio di un gruppo con i suoi privilegi](docs/img/gruppo-dettaglio.png) |

L'utente si modifica scegliendo i gruppi a cui appartiene:

![Modifica di un utente](docs/img/utente-modifica.png)

Tutti gli elenchi hanno ricerca, ordinamento per colonna e paginazione (`PageSize`).

Le pagine si adattano agli schermi stretti: sul telefono il menu si chiude in un pulsante.

<img src="docs/img/telefono.png" alt="Elenco dei gruppi su uno schermo stretto" width="320">

## Struttura del progetto

| Percorso | Contenuto |
| --- | --- |
| `IdentityRbacCore.slnx` | Soluzione con l'unico progetto `IdentityRbacCore` |
| `IdentityRbacCore/Program.cs` | Configurazione: Identity, cookie, regole delle password, blocco, anti-CSRF |
| `IdentityRbacCore/Models/` | Utente, privilegio, gruppo, articolo e modelli delle pagine |
| `IdentityRbacCore/Data/` | `ApplicationDbContext`, migrazioni e dati iniziali (`DbInitializer`) |
| `IdentityRbacCore/Services/ApplicationGroupManager.cs` | Tutta la logica di gruppi e privilegi |
| `IdentityRbacCore/Services/EmailService.cs` | Invio delle email di conferma e cambio password |
| `IdentityRbacCore/Controllers/`, `Views/` | Pagine MVC: sette controller (`Account`, `Manage`, `RolesAdmin`, `GroupsAdmin`, `UsersAdmin`, `Articolo`, `Home`) con le loro viste Razor |
| `IdentityRbacCore/wwwroot/lib/` | Bootstrap 5.3.9, jQuery 3.7.1 e validazione dei form |
| `IdentityRbacCore/appsettings.json` | Chiavi di configurazione (vedi "Configurazione") |
| `dotnet-tools.json`, `nuget.config` | Lo strumento `dotnet-ef` per le migrazioni; nuget.org come unica sorgente dei pacchetti |
| `docs/img/` | Le immagini di questa pagina |
| `Test/prova_rbac.py` | Prove funzionali |

Il file di progetto punta a `net10.0` e usa la versione 10.0.16 di `Microsoft.AspNetCore.Identity.EntityFrameworkCore` e `Microsoft.EntityFrameworkCore.SqlServer`. I commenti nel codice e i messaggi dello script di prova sono in italiano.

## Installazione

Servono l'SDK .NET 10 e SQL Server (anche LocalDB o Express).

```
dotnet run --project IdentityRbacCore
```

Il sito risponde su `http://localhost:5055` (`Properties/launchSettings.json`).

Al primo avvio l'applicazione crea il database indicato in `ConnectionStrings:DefaultConnection` (predefinito: `(localdb)\MSSQLLocalDB`, database `IdentityRbacCore`) e inserisce:

- i privilegi `Admin`, `Articolo_Create`, `Articolo_Read`, `Articolo_Edit`, `Articolo_Delete`;
- il gruppo `SuperAdmins` con il privilegio `Admin` e il gruppo `Users` con i quattro privilegi degli articoli;
- l'utente amministratore, nel gruppo `SuperAdmins`, se `Seed:AdminEmail` e `Seed:AdminPassword` sono configurati.

In sviluppo le credenziali dell'amministratore sono in `appsettings.Development.json`. In produzione non c'è nessuna password predefinita: vanno passate con le variabili d'ambiente `Seed__AdminEmail` e `Seed__AdminPassword` al primo avvio.

| Accesso | Registrazione |
| --- | --- |
| ![Pagina di accesso](docs/img/login.png) | ![Pagina di registrazione](docs/img/registrazione.png) |

### Configurazione

| Chiave | Significato | Predefinito |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | Database SQL Server | LocalDB |
| `PageSize` | Righe per pagina negli elenchi | 5 |
| `Identity:RefreshSeconds` | Ogni quanti secondi rileggere utente e privilegi | 0 |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Amministratore creato su un database vuoto | vuoti |
| `Smtp:Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Server di posta | vuoti |

### Posta

La conferma dell'email e il cambio password inviano un link per posta. Finché `Smtp:Host` e `Smtp:From` sono vuoti non parte nessuna email. Solo nell'ambiente `Development`, e solo per le richieste fatte dal computer locale, il link compare nella pagina: serve per provare l'applicazione. La password SMTP va messa nei user-secrets o nella variabile d'ambiente `Smtp__Password`, non in `appsettings.json`.

### Modificare il database

Le tabelle sono create dalle migrazioni di Entity Framework Core. Dopo una modifica ai modelli:

```
dotnet tool restore
dotnet ef migrations add NomeDellaModifica --project IdentityRbacCore -o Data/Migrations
```

La migrazione viene applicata al successivo avvio dell'applicazione.

## Regole da conoscere

- Password: almeno 8 caratteri con maiuscola, minuscola, cifra e simbolo.
- Dopo 5 password sbagliate l'utente resta bloccato 5 minuti. L'amministratore iniziale ha il blocco disattivato.
- Il privilegio `Admin` non si può rinominare né cancellare, e un amministratore non può cancellare il proprio utente.
- Nessuna operazione su gruppi e utenti può lasciare l'applicazione senza un utente con il privilegio `Admin`: viene annullata e segnalata.
- L'amministratore con il solo privilegio `Admin` legge gli articoli ma non li crea né li modifica: per farlo deve stare anche nel gruppo `Users`.
- Chi si registra da solo non ha gruppi, quindi nessun privilegio, finché un amministratore non glieli assegna.
- Tutti i form inviati con POST richiedono il token anti-CSRF.

![Risposta 403 per chi non ha il privilegio](docs/img/accesso-negato.png)

## Differenze rispetto a Identity2Rbac

| | Identity2Rbac | IdentityRbacCore |
| --- | --- | --- |
| Piattaforma | ASP.NET MVC 5, .NET Framework 4.8 | ASP.NET Core MVC, .NET 10 |
| Dati | Entity Framework 6, più un modello EDMX per `Articolo` | Entity Framework Core 10, un solo contesto con migrazioni |
| Interfaccia | Bootstrap 3 | Bootstrap 5.3.9 |
| Collegamenti orfani | Evitati dal codice | Impossibili: chiavi esterne con cancellazione a cascata |
| Ultimo amministratore | Protetti solo il privilegio `Admin` e il proprio utente | Protetta ogni operazione, con transazione |
| Amministratore iniziale | Email e password nel sorgente | Nella configurazione |
| Accesso con Google, Facebook…, codice via email | Predisposti ma disattivati | Non presenti |

Indirizzi delle pagine, nomi dei campi dei form e nomi delle tabelle sono gli stessi. Il database non è compatibile: le tabelle di Identity hanno colonne diverse e gli hash delle password vanno rigenerati.

## Prove

`Test/prova_rbac.py` esegue 134 controlli contro il sito in esecuzione e verifica il risultato direttamente nel database con `sqlcmd`: accessi e 403 per ogni combinazione di privilegi, ricalcolo dei privilegi quando cambiano gruppi e utenti, cancellazioni senza righe orfane, protezione dell'ultimo amministratore, registrazione, cambio password, blocco dell'utente, protezione anti-CSRF. Crea e cancella da solo i propri dati, tutti con nome che inizia per `zz`.

```
set RBAC_ADMIN_USER=<email dell'amministratore>
set RBAC_ADMIN_PW=<password dell'amministratore>
dotnet run --project IdentityRbacCore --urls http://localhost:5992
python Test\prova_rbac.py http://localhost:5992 "(localdb)\MSSQLLocalDB" IdentityRbacCore
```

Servono Python 3 e `sqlcmd`. Lo script modifica il database indicato: va usato solo su un database di sviluppo.

Esito del 26 dicembre 2026, con .NET 10.0.16 e SQL Server 2019 LocalDB su un database creato da zero: 134 controlli superati su 134, ripetuti due volte. In modalità `Production` ho verificato a parte che i link di conferma e di cambio password non compaiano nella pagina.

Non provati: SQL Server in edizione completa o Express, l'invio reale delle email, la pubblicazione su IIS o dietro un proxy.

## Riferimenti

L'idea dei gruppi sopra i role di Identity viene da questi articoli di John Atten:

- [ASP.NET Identity 2.0: Implementing Group-Based Permissions Management](http://johnatten.com/2014/08/10/asp-net-identity-2-0-implementing-group-based-permissions-management/)
- [ASP.NET Identity 2.0: Extending Identity Models and Using Integer Keys Instead of Strings](http://johnatten.com/2014/07/13/asp-net-identity-2-0-extending-identity-models-and-using-integer-keys-instead-of-strings/)
