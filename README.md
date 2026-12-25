\# ReUseConnect — Reuse, Resell and Redistribute



Web-based NGO resource exchange platform built with ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server LocalDB, and ASP.NET Core Identity.



\## Prerequisites

\- Visual Studio 2026 (v18.9+ / 18.11-LTSC+; .NET 10 SDK)

\- SQL Server LocalDB or SQL Server Express

\- Git



\## Getting Started

1\. Clone the repository and switch to your assigned branch (`member1`, `member2`, `member3`, or `member4`).

2\. Run `git pull origin main`.

3\. Open `ReUseConnect.slnx` in Visual Studio.

4\. Inside `ReUseConnect.Web/`, run:

&#x20;  dotnet ef database update

5\. Press \*\*F5\*\* (or run `dotnet run --project ReUseConnect.Web`).



\## Branches

\- `main` — Reviewed runnable version (PRs go to PL)

\- `member1` — Foundation / Identity / Registration role selection

\- `member2` — Individual listings

\- `member3` — NGO profile, marketplace search, and interest requests

\- `member4` — PL, chat, two-way contact consent, notifications, reports, and admin

