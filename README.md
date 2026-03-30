# ABP Framework: Email Sending

A complete ABP Framework demo application that implements email sending with a full DDD-layered architecture — including an audit log, REST API, and Razor Pages UI.

## Article

Read the full step-by-step article: **[article.md](article.md)**

## What's Inside

- **`EmailLog` aggregate root** — tracks every email send attempt (success/failure) with full audit fields
- **`IEmailSender` integration** — ABP's provider-independent email abstraction with background job support
- **Text template rendering** — emails wrapped in ABP's standard HTML layout via `ITemplateRenderer`
- **Permission-based access** — send and view permissions using ABP's authorization system
- **REST API** — `POST /api/app/email/send`, `GET /api/app/email`, `GET /api/app/email/{id}`
- **Razor Pages UI** — send email form + filterable email logs page

## Project Structure

```
src/
├── Acme.EmailSending.Domain.Shared       # Localization, constants
├── Acme.EmailSending.Domain              # EmailLog entity, IEmailLogRepository
├── Acme.EmailSending.Application.Contracts # IEmailAppService, DTOs, permissions
├── Acme.EmailSending.Application         # EmailAppService (IEmailSender + ITemplateRenderer)
├── Acme.EmailSending.EntityFrameworkCore  # EfCoreEmailLogRepository, DbContext
├── Acme.EmailSending.HttpApi             # EmailController (REST endpoints)
├── Acme.EmailSending.Web                 # Razor Pages (Send + Logs)
└── Acme.EmailSending.DbMigrator          # Database migration tool
```

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later
- [ABP CLI](https://abp.io/docs/latest/cli) — `dotnet tool install -g Volo.Abp.Cli`
- SQL Server LocalDB (or any EF Core-supported database)

## Getting Started

### 1. Build

```bash
dotnet build
```

### 2. Create the Database

```bash
cd src/Acme.EmailSending.DbMigrator
dotnet run
```

### 3. Run

```bash
cd src/Acme.EmailSending.Web
dotnet run
```

Open `https://localhost:44317` and log in with `admin` / `1q2w3E*`.

### 4. Try It

1. Go to **Emails → Send Email** in the menu
2. Fill in recipient, subject, and body — click **Send Email**
3. Go to **Emails → Email Logs** to see the audit record

> In `DEBUG` mode, emails are logged to the console (via `NullEmailSender`) instead of being sent via SMTP. Remove the `#if DEBUG` block in `EmailSendingDomainModule` for real delivery.

## Configuration

SMTP settings can be configured in `appsettings.json` or at runtime from the ABP Settings UI:

```json
{
  "Settings": {
    "Abp.Mailing.Smtp.Host": "127.0.0.1",
    "Abp.Mailing.Smtp.Port": "25",
    "Abp.Mailing.DefaultFromAddress": "noreply@acme.com",
    "Abp.Mailing.DefaultFromDisplayName": "Acme Email Sending Demo"
  }
}
```

## License

This project is available for learning purposes. See the [ABP Framework License](https://abp.io/license).
