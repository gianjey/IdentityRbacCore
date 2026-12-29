# IdentityRbacCore

**English** | [Italiano](README.it.md)

A base for ASP.NET Core MVC applications with role-based access control (RBAC): users, roles and privileges managed with ASP.NET Core Identity and Entity Framework Core on SQL Server.

It is the version for .NET 10 and Bootstrap 5 of [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) (ASP.NET MVC 5, .NET Framework).

The repository contains one web project: the pages to sign in and register, the user profile, the administration pages for privileges, groups and users, and an example table (`Articolo`, "article") whose pages are protected by privileges. It also contains a script that tests the running site.

A user belongs to one or more **roles** (called *groups* here); each role collects **privileges**; each controller action declares which privilege is needed to run it.

![Home page](docs/img/home.png)

The heart of the project is the page where the privileges granted by a group are chosen:

![Editing a group: choosing the privileges the group grants](docs/img/gruppo-modifica.png)

## The versions of this project

The same application exists in five repositories.

| Repository | Server | Interface |
| --- | --- | --- |
| [Identity2Rbac](https://github.com/gianjey/Identity2Rbac) | ASP.NET MVC 5, .NET Framework 4.8 | Razor views, Bootstrap 3 |
| **IdentityRbacCore** (this one) | ASP.NET Core MVC, .NET 10 | Razor views, Bootstrap 5 |
| [IdentityRbacAngular](https://github.com/gianjey/IdentityRbacAngular) | ASP.NET Core minimal API, .NET 10 | Angular client, Bootstrap 5 |
| [IdentityRbacReact](https://github.com/gianjey/IdentityRbacReact) | ASP.NET Core minimal API, .NET 10 | React client, Bootstrap 5 |
| [IdentityRbacVue](https://github.com/gianjey/IdentityRbacVue) | ASP.NET Core minimal API, .NET 10 | Vue client, Bootstrap 5 |

## How things are named

Identity only knows users and "roles". The project uses Identity roles as privileges and adds the level of groups on top:

| Concept | In the code and in the database | Example |
| --- | --- | --- |
| Privilege | Identity role, table `AspNetRoles` | `Articolo_Edit` |
| Role | Group, table `ApplicationGroups` | `Redattori` (editors) |
| Privileges of a role | `ApplicationGroupRoles` | `Redattori` → `Articolo_Read`, `Articolo_Create`, `Articolo_Edit` |
| Roles of a user | `ApplicationUserGroups` | Mario → `Redattori` |
| Effective privileges of a user | `AspNetUserRoles`, computed by the program | Mario → the three privileges above |

The two link tables have a foreign key with cascade delete both towards the group and towards the privilege or the user: when one of these is deleted the database removes the links by itself.

## How it works

1. The administrator creates the privileges (`RolesAdmin`), collects them in groups (`GroupsAdmin`) and assigns the groups to the users (`UsersAdmin`).
2. At every change `ApplicationGroupManager` recomputes the privileges of the user as the union of the privileges of all the user's groups. Privileges are never assigned directly to a user.
3. Controllers ask for the privilege with the `[Authorize(Roles = "...")]` attribute:

```csharp
[Authorize]
public class ArticoloController : Controller
{
    [Authorize(Roles = "Admin,Articolo_Read")]   // one of the two privileges is enough
    public async Task<IActionResult> Index(...)

    [Authorize(Roles = "Articolo_Edit")]
    public async Task<IActionResult> Edit(int? id)
}
```

4. A visitor who is not signed in is sent to the login page; a signed-in user without the privilege gets **403**.
5. At every request the signed-in user and their privileges are read again from the database. A removed privilege stops working at once, also for users who are already signed in; a user who was deleted or changed password is signed out of the other sessions. The interval is set with `Identity:RefreshSeconds` (0 = at every request, which costs a few more queries per page).

The menu shows only the allowed entries. Here a user of the `Redattori` group, without the administration pages:

![List of articles as an editor sees it](docs/img/articoli-redattore.png)

With the `Articolo_Edit` privilege the same user can edit an article:

![Editing an article](docs/img/articolo-modifica.png)

Each user sees in their profile the groups they belong to and the privileges that follow from them:

![User profile with groups and privileges](docs/img/profilo.png)

### Protecting a new controller

1. Choose the names of the privileges, for example `Fattura_Read` and `Fattura_Edit`, and put them in the `[Authorize(Roles = "...")]` attributes of the actions.
2. Create the same privileges from the `RolesAdmin` page.
3. Add them to one or more groups from the `GroupsAdmin` page.

## The administration pages

They are reserved to users with the `Admin` privilege.

| Privileges | Groups |
| --- | --- |
| ![List of privileges](docs/img/privilegi.png) | ![List of groups](docs/img/gruppi.png) |

| Users | Details of a group |
| --- | --- |
| ![List of users](docs/img/utenti.png) | ![Details of a group with its privileges](docs/img/gruppo-dettaglio.png) |

A user is edited by choosing the groups the user belongs to:

![Editing a user](docs/img/utente-modifica.png)

All lists have search, sorting by column and paging (`PageSize`).

The pages adapt to narrow screens: on a phone the menu collapses into a button.

<img src="docs/img/telefono.png" alt="List of groups on a narrow screen" width="320">

## Project structure

| Path | Content |
| --- | --- |
| `IdentityRbacCore.slnx` | Solution with the single project `IdentityRbacCore` |
| `IdentityRbacCore/Program.cs` | Configuration: Identity, cookie, password rules, lockout, anti-CSRF |
| `IdentityRbacCore/Models/` | User, privilege, group, article and page models |
| `IdentityRbacCore/Data/` | `ApplicationDbContext`, migrations and initial data (`DbInitializer`) |
| `IdentityRbacCore/Services/ApplicationGroupManager.cs` | All the logic of groups and privileges |
| `IdentityRbacCore/Services/EmailService.cs` | Sending of confirmation and password reset emails |
| `IdentityRbacCore/Controllers/`, `Views/` | MVC pages: seven controllers (`Account`, `Manage`, `RolesAdmin`, `GroupsAdmin`, `UsersAdmin`, `Articolo`, `Home`) with their Razor views |
| `IdentityRbacCore/wwwroot/lib/` | Bootstrap 5.3.9, jQuery 3.7.1 and form validation |
| `IdentityRbacCore/appsettings.json` | Configuration keys (see "Configuration") |
| `dotnet-tools.json`, `nuget.config` | The `dotnet-ef` tool for migrations; nuget.org as the only package source |
| `docs/img/` | The screenshots of this page |
| `Test/prova_rbac.py` | Functional tests |

The project file targets `net10.0` and references version 10.0.16 of `Microsoft.AspNetCore.Identity.EntityFrameworkCore` and `Microsoft.EntityFrameworkCore.SqlServer`. Comments in the code and the messages of the test script are in Italian.

## Installation

The .NET 10 SDK and SQL Server (LocalDB or Express are fine) are needed.

```
dotnet run --project IdentityRbacCore
```

The site answers on `http://localhost:5055` (`Properties/launchSettings.json`).

At first start the application creates the database given in `ConnectionStrings:DefaultConnection` (default: `(localdb)\MSSQLLocalDB`, database `IdentityRbacCore`) and inserts:

- the privileges `Admin`, `Articolo_Create`, `Articolo_Read`, `Articolo_Edit`, `Articolo_Delete`;
- the `SuperAdmins` group with the `Admin` privilege and the `Users` group with the four article privileges;
- the administrator user, in the `SuperAdmins` group, if `Seed:AdminEmail` and `Seed:AdminPassword` are configured.

In development the administrator credentials are in `appsettings.Development.json`. In production there is no default password: they must be passed with the environment variables `Seed__AdminEmail` and `Seed__AdminPassword` at first start.

| Sign in | Registration |
| --- | --- |
| ![Login page](docs/img/login.png) | ![Registration page](docs/img/registrazione.png) |

### Configuration

| Key | Meaning | Default |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server database | LocalDB |
| `PageSize` | Rows per page in the lists | 5 |
| `Identity:RefreshSeconds` | How often, in seconds, user and privileges are read again | 0 |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Administrator created on an empty database | empty |
| `Smtp:Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Mail server | empty |

### Mail

Email confirmation and password reset send a link by mail. As long as `Smtp:Host` and `Smtp:From` are empty no email is sent. Only in the `Development` environment, and only for requests made from the local computer, the link appears in the page: this is for trying the application. The SMTP password belongs in user-secrets or in the environment variable `Smtp__Password`, not in `appsettings.json`.

### Changing the database

The tables are created by Entity Framework Core migrations. After a change to the models:

```
dotnet tool restore
dotnet ef migrations add NameOfTheChange --project IdentityRbacCore -o Data/Migrations
```

The migration is applied at the next start of the application.

## Rules to know

- Password: at least 8 characters with uppercase, lowercase, digit and symbol.
- After 5 wrong passwords the user stays locked out for 5 minutes. The initial administrator has lockout disabled.
- The `Admin` privilege cannot be renamed or deleted, and an administrator cannot delete their own user.
- No operation on groups and users can leave the application without a user with the `Admin` privilege: it is rolled back and reported.
- An administrator with only the `Admin` privilege reads the articles but does not create or edit them: to do so the administrator must also be in the `Users` group.
- Users who register by themselves have no groups, hence no privileges, until an administrator assigns them.
- All forms sent with POST require the anti-CSRF token.

![403 response for a user without the privilege](docs/img/accesso-negato.png)

## Differences from Identity2Rbac

| | Identity2Rbac | IdentityRbacCore |
| --- | --- | --- |
| Platform | ASP.NET MVC 5, .NET Framework 4.8 | ASP.NET Core MVC, .NET 10 |
| Data | Entity Framework 6, plus an EDMX model for `Articolo` | Entity Framework Core 10, a single context with migrations |
| Interface | Bootstrap 3 | Bootstrap 5.3.9 |
| Orphan links | Avoided by the code | Impossible: foreign keys with cascade delete |
| Last administrator | Only the `Admin` privilege and one's own user are protected | Every operation is protected, with a transaction |
| Initial administrator | Email and password in the source | In the configuration |
| Sign-in with Google, Facebook…, code by email | Prepared but disabled | Not present |

Page addresses, form field names and table names are the same. The database is not compatible: the Identity tables have different columns and the password hashes must be generated again.

## Tests

`Test/prova_rbac.py` runs 134 checks against the running site and verifies the result directly in the database with `sqlcmd`: access and 403 for every combination of privileges, recomputation of privileges when groups and users change, deletions without orphan rows, protection of the last administrator, registration, password change, user lockout, anti-CSRF protection. It creates and deletes its own data, all with names starting with `zz`.

```
set RBAC_ADMIN_USER=<administrator email>
set RBAC_ADMIN_PW=<administrator password>
dotnet run --project IdentityRbacCore --urls http://localhost:5992
python Test\prova_rbac.py http://localhost:5992 "(localdb)\MSSQLLocalDB" IdentityRbacCore
```

Python 3 and `sqlcmd` are needed. The script changes the given database: it must be used only on a development database.

Result of 26 December 2026, with .NET 10.0.16 and SQL Server 2019 LocalDB on a database created from scratch: 134 checks passed out of 134, repeated twice. In `Production` mode I checked separately that the confirmation and password reset links do not appear in the page.

Not tested: SQL Server in full or Express edition, actual sending of emails, publishing on IIS or behind a proxy.

## References

The idea of groups on top of Identity roles comes from these articles by John Atten:

- [ASP.NET Identity 2.0: Implementing Group-Based Permissions Management](http://johnatten.com/2014/08/10/asp-net-identity-2-0-implementing-group-based-permissions-management/)
- [ASP.NET Identity 2.0: Extending Identity Models and Using Integer Keys Instead of Strings](http://johnatten.com/2014/07/13/asp-net-identity-2-0-extending-identity-models-and-using-integer-keys-instead-of-strings/)
