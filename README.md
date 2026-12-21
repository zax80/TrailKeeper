# TrailKeeper

Hiking trail catalog for Bulgarian mountains. ASP.NET Core 8 MVC, EF Core, SQL Server, Identity.

Course project for SoftUni ASP.NET Fundamentals and ASP.NET Advanced (October 2026).

## What it does

Anyone can browse trails, search them by name, start point or region, filter by region and
difficulty, and see details: region, difficulty, length, elevation gain, duration, recent condition
reports, reviews and the average rating. If a GPX route has been uploaded for a trail, the page shows it on a map together
with an elevation profile.

Logged-in users can add trails, upload a GPX route for their own trails and write one review per
trail. They can also save trails to a personal favorites list and report what they found on a
trail (snow, ice, fallen trees, a closed hut or all clear); reports are shown for 14 days. A trail can be edited or deleted
only by the user who created it.

Administrators get an admin area: basic statistics, management of regions and difficulty levels,
user management (granting or removing the administrator role, blocking accounts), and the right to
edit or delete any trail and to remove any review.

## Running locally

Requirements: .NET 8 SDK, SQL Server LocalDB, `dotnet-ef` 8.x. The map needs internet access
(OpenStreetMap tiles and Leaflet from a CDN).

```bash
dotnet tool install --global dotnet-ef --version 8.*   # if not installed

git clone https://github.com/zax80/TrailKeeper.git
cd TrailKeeper
dotnet ef database update --project TrailKeeper.Data --startup-project TrailKeeper.Web
dotnet run --project TrailKeeper.Web
```

The connection string in `TrailKeeper.Web/appsettings.json` points to `(localdb)\MSSQLLocalDB` with
Windows authentication. Nothing else needs to be configured: no secrets, no environment variables.
For another SQL Server instance, change `Server=` only.

From Visual Studio: set `TrailKeeper.Web` as startup project, run `Update-Database` in Package
Manager Console with `TrailKeeper.Data` as default project, then F5.

## Accounts

| Role | E-mail | Password |
| --- | --- | --- |
| Administrator | `admin@trailkeeper.com` | `Admin123` |
| User | `demo@trailkeeper.com` | `Demo123` |

The demo user owns the seeded trails, so you can try edit/delete right away; the administrator
opens the admin area from the navigation bar. Registering a new account also works (it gets the
`User` role); email confirmation is off.

To try the route map, open one of your trails and use *Upload GPX* in the *Route* section. Any GPX
file with a track works, for example an export from Komoot, Wikiloc or Garmin.

## Solution layout

```
TrailKeeper.Web              controllers, views, Admin area, view components, Program.cs
TrailKeeper.Web.ViewModels   input/output models + validation attributes
TrailKeeper.Services.Core    services and their interfaces, GPX parser
TrailKeeper.Data             DbContext, entity configurations, migrations, seed
TrailKeeper.Data.Models      Trail, Region, Difficulty, TrailTrack, Review, Favorite,
                             TrailConditionReport
TrailKeeper.GCommon          constants shared across projects
TrailKeeper.Services.Tests   xUnit tests for the service layer
```

References only point downward. Controllers know about service interfaces, not the DbContext.

Services: `TrailService` (CRUD, search, filtering, paging, ownership), `LookupService`,
`RegionService` and `DifficultyService` (admin), `TrackService` and `GpxParser` (routes),
`ReviewService`, `FavoriteService`, `ConditionReportService`, `UserService`, `DashboardService`. `TrailKeeperUserManager`
gives every new account the `User` role.

## Data model

`Trail` belongs to one `Region`, one `Difficulty` and one creator (`IdentityUser`). It has at most
one `TrailTrack` (the uploaded GPX route) and any number of `Review`s; a review belongs to a trail
and a user, and that pair is unique. A `Favorite` links a user and a trail; the pair is its
composite primary key, so a trail can be saved only once per user. A `TrailConditionReport`
belongs to a trail and a user and records one condition with an optional note. Regions (5) and difficulties
(4) are lookup data, seeded with the initial migration and managed from the admin area afterwards.

## Notes

- **Delete behavior is `Restrict`** on the trail foreign keys. A region or difficulty that still
  has trails can't be deleted by accident. A trail's route, reviews and favorites belong to it and
  are removed together with it.
- **Views never get entities.** Each page has its own view model; one `TrailFormViewModel` is
  shared by Create and Edit through the `_TrailForm` partial.
- **Validation runs on three levels.** Data annotations give client-side checks via jQuery
  Unobtrusive Validation. The server checks again, including what a form can't express: selected
  region and difficulty exist, names are unique, the GPX file is usable. The database has the last
  word: unique indexes, `CHECK` constraints (rating 1-5, trail length > 0, elevation gain >= 0).
- **Ownership is checked on GET and POST.** Hiding the Edit button isn't enough; the POST action
  verifies the creator too and returns 403 otherwise. Administrators pass the same check for every
  trail. The admin area is protected once, by a role
  check on its abstract base controller. The current user always comes from the authentication
  cookie, never from the request.
- **GPX files are parsed once, at upload.** The database keeps a simplified list of at most 1,500
  points as JSON plus the computed distance and elevation gain, so there are no files on disk. Only
  `.gpx` up to 2 MB is accepted, DTDs are prohibited in the XML reader, and coordinates are range
  checked.
- **Search and paging are one query.** The page size is fixed on the server; page number and sort
  value from the query string are normalized, so crafted values fall back to defaults.
- **The favorite button works with and without JavaScript.** The form posts normally; a small
  script sends the same form with `fetch` (antiforgery token included) and updates the button from
  the JSON answer. The `returnUrl` of the form is accepted only if it is local.
- **User text is never rendered as HTML.** Razor encoding everywhere, no `Html.Raw`; multi-line
  comments use `white-space: pre-line`. All unsafe requests need the antiforgery token (global
  filter). Queries are LINQ only, no raw SQL.
- **User management has guard rails.** An administrator can't change their own account, the last
  administrator keeps the role, and an administrator must lose the role before being blocked.
  Every change renews the user's security stamp; with a one-minute validation interval, new roles
  and blocks apply to open sessions without a new login.
- **Condition reports expire when they are read, not by a job.** Only reports from the last 14
  days are shown; older rows stay in the table, so no background task is needed. A user can report
  on a trail once every 24 hours. The condition is stored as text, so reordering the enum later
  can't change existing data. The service gets the time from `TimeProvider`, which lets the tests
  move the clock forward instead of waiting.
- **Public pages show only the part of the e-mail before the `@`** (reviews and condition reports).
- **Errors:** `/Home/Error` for exceptions and a status code page for 404 and the rest, in every
  environment.
- **The seeded users' password hashes are constants.** `HasData` compares seed values between
  migrations, so generating a hash at runtime would produce a new migration every time.
- **Request culture is fixed to `en-US`** so decimal input (`7.5`) is parsed the same way on
  every machine.

## Tests

```bash
dotnet test
```

xUnit with the EF Core in-memory provider, covering the service layer: GPX parsing (valid and
broken files, GPS noise, DTD rejection), trail search, filtering and paging, review, favorite and
condition report rules and permissions, user management rules (with a real `UserManager` over the in-memory
store), and the admin services. Line coverage of `TrailKeeper.Services.Core`:
**94.5%**.

```bash
dotnet tool install --global dotnet-reportgenerator-globaltool
dotnet test --collect:"XPlat Code Coverage" --settings TrailKeeper.Services.Tests/coverage.runsettings
reportgenerator -reports:"TrailKeeper.Services.Tests/TestResults/*/coverage.cobertura.xml" -targetdir:coverage-report -reporttypes:"TextSummary;Html"
```

The in-memory provider compares text case-sensitively and doesn't enforce database constraints, so
those are only verified against SQL Server.

## Pages

| Route | Access |
| --- | --- |
| `/` | public, latest 3 trails |
| `/Trails`, `/Trails/Details/{id}` | public (search, filters, sorting and paging through the query string) |
| `/Trails/Create` | authenticated |
| `/Trails/Edit/{id}`, `/Trails/Delete/{id}` | trail creator or administrator |
| `/Tracks/Points?trailId={id}` | public, route points as JSON for the map |
| `POST /Tracks/Upload`, `POST /Tracks/Delete` | trail creator or administrator |
| `POST /Reviews/Create` | authenticated |
| `POST /Reviews/Delete/{id}` | review author or administrator |
| `/Favorites` | authenticated, the user's saved trails |
| `POST /Favorites/Toggle` | authenticated |
| `POST /Conditions/Create` | authenticated |
| `POST /Conditions/Delete/{id}` | report author or administrator |
| `/Admin/Dashboard`, `/Admin/Regions`, `/Admin/Difficulties`, `/Admin/Users` | administrator |
| `/Home/About` | public |
| `/Identity/Account/Login`, `/Register` | public |
