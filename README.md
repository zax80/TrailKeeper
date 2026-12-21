# TrailKeeper

Hiking trail catalog for Bulgarian mountains. ASP.NET Core 8 MVC, EF Core, SQL Server, Identity.

Course project for SoftUni ASP.NET Fundamentals and ASP.NET Advanced (October 2026).

## What it does

Anyone can browse trails, search them by name, start point or region, filter by region and
difficulty, and see details: region, difficulty, length, elevation gain, duration, reviews and the
average rating. If a GPX route has been uploaded for a trail, the page shows it on a map together
with an elevation profile.

Logged-in users can add trails, upload a GPX route for their own trails and write one review per
trail. They can also save trails to a personal favorites list. A trail can be edited or deleted
only by the user who created it.

Administrators get an admin area: basic statistics, management of regions and difficulty levels,
and the right to remove any review.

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
TrailKeeper.Data.Models      Trail, Region, Difficulty, TrailTrack, Review, Favorite
TrailKeeper.GCommon          constants shared across