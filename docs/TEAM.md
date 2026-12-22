# Team guide

## Who builds what

Each member builds one role completely: its pages, its services and its tests.

| Member | Role | Folder in `Web/Components/Pages` | Shared logic | Tests (SRS section 8) |
|---|---|---|---|---|
| Elomba | Administrator, sign up, log in | `Admin`, `Account`, `Public/SignUp.razor` | `ICancellationPolicy` | T10, T11 and one on staff accounts |
| Augustin | Hotel manager | `Manager` | | Seasonal prices cannot overlap, room number is unique, a manager only sees their own hotels |
| Cedric | Customer | `Customer` | `IPricingService`, date and guest rules | T1, T2, T3, T8, T9, T12, T13 |
| Barka | Visitor and receptionist | `Public`, `Reception` | `IAvailabilityService` | T4, T5, T6, T7, T14 |

Write the shared logic first, because online bookings and walk-ins both use it.

## How to build one screen

1. Update your copy: `git switch develop`, then `git pull`.
2. Create a branch: `git switch -c feature/manager-rooms`.
3. Write the service in `OnlineHotelBooking.Application`, with an interface in `Interfaces`, and register it in `DependencyInjection.cs`.
4. In the page, replace `<ScreenPlaceholder ... />` with the real content and `@inject` your service.
5. Write the unit tests. `TestDatabase` gives you a temporary database.
6. Commit, push and open a pull request into `develop`. One teammate reads it before the merge.

## Rules of the code

- Pages contain no database queries and no booking rules. Those live in the services.
- Services inject `IDbContextFactory<ApplicationDbContext>` and open one context per method:
  `await using var db = await factory.CreateDbContextAsync();`
- Role names come from the `Roles` class.
- Services for managers and receptionists filter by their own hotel. Services for customers filter by their own bookings.
- Use the shared `StatusBadge` and `Pager` components, and the colours in `app.css`.

## Git rules

- `main` always works and is used for the demo. `develop` is where finished work comes together.
- One branch per screen or small group of screens, named by role: `feature/admin-staff-accounts`, `feature/visitor-search`.
- Commit small changes often, from your own GitHub account.
- Never commit passwords. The demo accounts in the README are the only exception.

## Changing the database

Only one person adds a migration at a time. Tell the group first, then run from the root folder:

```
dotnet ef migrations add AddSomething -p src/OnlineHotelBooking.Infrastructure -s src/OnlineHotelBooking.Web -o Data/Migrations
```

The database is updated the next time the application starts.

## To decide together

- Walk-in guests: a reservation needs a customer account, so decide how reception creates one for a guest without an email.
- Ratings: the database stores 1 to 5, while some screens show a score out of 10.
- Deposit: the settings screen shows a deposit percentage, which is not in the class diagram yet.
