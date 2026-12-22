# StayEase - Online Hotel Booking System

Web application for a hotel group: search, booking, simulated payment, front desk, hotel management and administration.
.NET Technology project, Topic 2, Bachelor 3, Institut Universitaire Saint Jean, 2026/2027.

**Team:** ELOMBA ELMINE NKENJOH, CHETSONG Augustin Ange Christ, NGASKA CEDRIC, BARKA HAMIDOU SALOMON

## Install and run

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and SQL Server (LocalDB, Express or Docker).

1. Clone the repository and open a terminal in its root folder.
2. Choose the database:
   - **LocalDB** (installed with Visual Studio on Windows): nothing to do.
   - **SQL Server Express:**
     ```
     dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=OnlineHotelBooking;Trusted_Connection=True;TrustServerCertificate=True" --project src/OnlineHotelBooking.Web
     ```
   - **Docker:** choose a password, start the server, then save the connection string:
     ```
     docker run -d --name stayease-sql -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=<your password>" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
     dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=OnlineHotelBooking;User Id=sa;Password=<your password>;TrustServerCertificate=True" --project src/OnlineHotelBooking.Web
     ```
3. Start the application:
   ```
   dotnet run --project src/OnlineHotelBooking.Web --launch-profile http
   ```
4. Open http://localhost:5239.

The first start creates the database and fills it with sample data. User secrets stay on your computer and are never committed.

## Test accounts

All of them use the password `StayEase#2026`.

| Role | Email |
|---|---|
| Administrator | admin@stayease.test |
| Hotel manager (Douala and Yaoundé) | manager@stayease.test |
| Receptionist (Douala) | reception@stayease.test |
| Customer | customer@stayease.test |

To start again with fresh sample data, run `dotnet tool restore`, then
`dotnet ef database drop -p src/OnlineHotelBooking.Infrastructure -s src/OnlineHotelBooking.Web`, and restart the application.
This deletes everything in your local database.

## Run the tests

```
dotnet test
```

## Structure

| Folder | Role |
|---|---|
| `src/OnlineHotelBooking.Web` | Presentation: Blazor pages, layouts, `Program.cs` |
| `src/OnlineHotelBooking.Application` | Business logic: services and booking rules |
| `src/OnlineHotelBooking.Infrastructure` | Data access and security: `ApplicationDbContext`, migrations, sample data, Identity |
| `src/OnlineHotelBooking.Domain` | Entities and enumerations |
| `tests/OnlineHotelBooking.Tests` | xUnit tests |
| `docs` | [Team guide](docs/TEAM.md), diagrams and screen prompts |

## Sources and tools

- Libraries: ASP.NET Core, Blazor, ASP.NET Core Identity, Entity Framework Core, xUnit, SQLite (tests only).
- Interface: [Bootstrap](https://getbootstrap.com) (MIT), [Bootstrap Icons](https://icons.getbootstrap.com) (MIT), [Inter](https://rsms.me/inter/) (SIL Open Font License).
- The starting structure (solution, entities, first migration, login, layout, sample data) was generated with Claude, an AI assistant, from the team's own SRS and class diagram. The features are written by the team.
