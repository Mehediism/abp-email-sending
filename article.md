# Adding Email Sending with ABP Framework

## Introduction

Sending emails is a fundamental capability in most web applications — from welcome messages and password resets to order confirmations and system alerts. ABP Framework provides a robust, extensible email infrastructure out of the box via the `Volo.Abp.Emailing` package. It abstracts the underlying SMTP implementation behind the `IEmailSender` service, integrates with ABP's setting system for runtime configuration, and supports background job queuing for non-blocking delivery.

In this article, you'll learn how to integrate email sending into an ABP Framework application following DDD best practices. You'll build a feature that lets administrators send emails through a UI form, track every sent (or failed) email in an audit log, and expose the functionality via a REST API. The implementation spans all ABP layers: Domain, Application.Contracts, Application, EntityFrameworkCore, HttpApi, and Web.

## Source Code

The complete source code for this article is available on GitHub:
👉 **[https://github.com/Mehediism/abp-email-sending](https://github.com/Mehediism/abp-email-sending)**

## Prerequisites

- [ABP Framework](https://abp.io/) v10.x
- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later
- [ABP CLI](https://abp.io/docs/latest/cli) installed globally (`dotnet tool install -g Volo.Abp.Cli`)
- SQL Server LocalDB (or any EF Core-supported database)

## Table of Contents

1. [Creating the Project](#1-creating-the-project)
2. [Architecture Overview](#2-architecture-overview)
3. [Step 1 — Domain Layer: EmailLog Entity & Repository](#step-1--domain-layer-emaillog-entity--repository)
4. [Step 2 — Application.Contracts: DTOs & Interface](#step-2--applicationcontracts-dtos--interface)
5. [Step 3 — Permissions](#step-3--permissions)
6. [Step 4 — Application Layer: EmailAppService](#step-4--application-layer-emailappservice)
7. [Step 5 — EF Core: DbContext & Repository Implementation](#step-5--ef-core-dbcontext--repository-implementation)
8. [Step 6 — HttpApi: REST Controller](#step-6--httpapi-rest-controller)
9. [Step 7 — Web: Razor Pages UI](#step-7--web-razor-pages-ui)
10. [Step 8 — Configuration](#step-8--configuration)
11. [Running the Application](#running-the-application)
12. [Conclusion](#conclusion)

---

## 1. Creating the Project

Create a new ABP application using the ABP CLI:

```bash
abp new Acme.EmailSending -t app -u mvc -d ef
```

This generates a full DDD-layered solution with the following structure:

| Project | Purpose |
|---------|---------|
| `*.Domain.Shared` | Constants, enums, localization resources |
| `*.Domain` | Entities, repository interfaces, domain services |
| `*.Application.Contracts` | App service interfaces, DTOs, permissions |
| `*.Application` | App service implementations |
| `*.EntityFrameworkCore` | DbContext, EF Core repository implementations |
| `*.HttpApi` | REST API controllers |
| `*.Web` | MVC Razor Pages UI |
| `*.DbMigrator` | Database migration console app |

ABP's layered template enforces a strict dependency graph that keeps each layer focused and replaceable. The diagram below shows how data flows when a user sends an email from the UI:

```
┌─────────────────────────────────────────────────────────────────────┐
│                        User clicks "Send"                          │
└────────────────────────────────┬────────────────────────────────────┘
                                 │
                                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│  Web Layer (Razor Page)                                             │
│  Send.cshtml.cs  →  calls IEmailAppService.SendAsync(dto)          │
└────────────────────────────────┬────────────────────────────────────┘
                                 │
                                 ▼
┌─────────────────────────────────────────────────────────────────────┐
│  Application Layer                                                  │
│  EmailAppService                                                    │
│    1. Checks permission (Emails.Send)                               │
│    2. Renders body via ITemplateRenderer                            │
│    3. Calls IEmailSender.SendAsync() or QueueAsync()               │
│    4. Creates EmailLog entity (MarkAsSent / MarkAsFailed)          │
│    5. Persists via IEmailLogRepository                              │
└───────────┬──────────────────────────────┬──────────────────────────┘
            │                              │
            ▼                              ▼
┌───────────────────────┐    ┌────────────────────────────────────────┐
│  ABP Emailing          │    │  Domain Layer                          │
│  IEmailSender          │    │  EmailLog (AuditedAggregateRoot)       │
│  ┌───────────────────┐ │    │  IEmailLogRepository                   │
│  │ SmtpClient (prod) │ │    └───────────────────┬────────────────────┘
│  │ NullEmailSender   │ │                        │
│  │ (DEBUG — logs     │ │                        ▼
│  │  instead of send) │ │    ┌────────────────────────────────────────┐
│  └───────────────────┘ │    │  EF Core Layer                         │
│  or QueueAsync →       │    │  EfCoreEmailLogRepository              │
│  Background Job Queue  │    │  → AppEmailLogs table                  │
└───────────────────────┘    └────────────────────────────────────────┘
```

---

## 2. Architecture Overview

ABP's emailing infrastructure is built around three key concepts:

### IEmailSender — Provider Independence

`IEmailSender` is the single service you inject to send or queue emails. Under the hood, ABP uses the standard .NET `SmtpClient` by default. If you later switch to the MailKit integration package (`Volo.Abp.MailKit`), your application code stays untouched — only the module registration changes. This provider independence is a core ABP design principle.

### Setting System — Runtime Configuration

SMTP host, port, credentials, and the default sender address are all stored as ABP settings. This means you can change them at runtime from the administration Settings page or via the `ISettingManager` API, without redeployment. During development you can also configure them in `appsettings.json` for convenience.

### Background Jobs — Non-Blocking Delivery

`IEmailSender.QueueAsync()` pushes the email to ABP's background job queue instead of sending it inline. The web request returns immediately while the email is delivered asynchronously in a background worker. ABP's job system automatically retries on transient failures (network issues, SMTP timeouts), making email delivery resilient without any custom retry logic.

### Our Addition: Email Audit Logging

On top of ABP's built-in infrastructure, we introduce an **`EmailLog`** aggregate root in the Domain layer that records every email attempt — whether it succeeded or failed, along with the error message. This gives administrators a searchable audit trail of all emails sent from the system.

---

## Step 1 — Domain Layer: EmailLog Entity & Repository

### The `EmailLog` Aggregate Root

Every email send attempt is recorded as an `EmailLog` aggregate root. The entity follows ABP entity design conventions: it enforces invariants in its constructor, uses protected setters for data integrity, and exposes meaningful domain methods (`MarkAsSent`, `MarkAsFailed`) instead of allowing arbitrary property modification.

```csharp
// File: src/Acme.EmailSending.Domain/Emails/EmailLog.cs
using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace Acme.EmailSending.Emails;

public class EmailLog : AuditedAggregateRoot<Guid>
{
    public virtual string To { get; protected set; } = string.Empty;
    public virtual string? From { get; protected set; }
    public virtual string Subject { get; protected set; } = string.Empty;
    public virtual string Body { get; protected set; } = string.Empty;
    public virtual bool IsBodyHtml { get; protected set; }
    public virtual bool IsSent { get; protected set; }
    public virtual string? ErrorMessage { get; protected set; }

    // Required parameterless constructor for ORM/proxies
    protected EmailLog() { }

    public EmailLog(
        Guid id,
        string to,
        string subject,
        string body,
        bool isBodyHtml = true,
        string? from = null)
        : base(id)
    {
        To = to;
        Subject = subject;
        Body = body;
        IsBodyHtml = isBodyHtml;
        From = from;
    }

    public virtual EmailLog MarkAsSent()
    {
        IsSent = true;
        ErrorMessage = null;
        return this;
    }

    public virtual EmailLog MarkAsFailed(string errorMessage)
    {
        IsSent = false;
        ErrorMessage = errorMessage;
        return this;
    }
}
```

A few things to notice about this entity design:

- **`AuditedAggregateRoot<Guid>`** gives us `CreationTime`, `CreatorId`, `LastModificationTime`, and `LastModifierId` automatically — perfect for an audit log.
- **Protected setters** ensure state changes only happen through the constructor or domain methods. You can't accidentally set `IsSent = true` without going through `MarkAsSent()`.
- **The `Guid id` parameter** is accepted in the constructor, not generated inside it. The calling code (application service) uses ABP's `IGuidGenerator` to create sequential GUIDs optimized for database indexing.
- **`virtual` members** are required for EF Core lazy loading proxies and ABP's interception system.

> **Note:** The `Guid id` is passed in from the application service via `IGuidGenerator` — never generated inside the entity constructor. This keeps the entity testable and framework-independent.

### The Repository Interface

Define the repository interface in the Domain layer. It inherits from `IBasicRepository` (not `IRepository`) to avoid exposing `IQueryable` in the public contract — a key ABP best practice for keeping repository consumers database-agnostic.

```csharp
// File: src/Acme.EmailSending.Domain/Emails/IEmailLogRepository.cs
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Acme.EmailSending.Emails;

public interface IEmailLogRepository : IBasicRepository<EmailLog, Guid>
{
    Task<List<EmailLog>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? filterText = null,
        bool? isSent = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        string? filterText = null,
        bool? isSent = null,
        CancellationToken cancellationToken = default);
}
```

Both methods follow ABP repository conventions: they are async, accept an optional `CancellationToken`, and the list method includes `includeDetails` for eager-loading control. The filtering parameters (`filterText`, `isSent`) keep query logic inside the repository where it belongs, rather than leaking LINQ expressions into the application service.

---

## Step 2 — Application.Contracts: DTOs & Interface

### Input DTO: `SendEmailDto`

The input DTO captures everything needed to send an email. Data annotations handle validation automatically before the request reaches the application service.

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Emails/SendEmailDto.cs
using System.ComponentModel.DataAnnotations;

namespace Acme.EmailSending.Emails;

public class SendEmailDto
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string To { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string? From { get; set; }

    [Required]
    [MaxLength(512)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [MaxLength(65536)]
    public string Body { get; set; } = string.Empty;

    public bool IsBodyHtml { get; set; } = true;

    /// <summary>
    /// When true the email is queued as a background job instead of sending inline.
    /// </summary>
    public bool SendInBackground { get; set; } = false;
}
```

The `SendInBackground` flag lets the caller choose between synchronous sending (useful when you need immediate feedback) and background job queuing (better for bulk sends or when SMTP latency shouldn't block the user).

### Output DTO: `EmailLogDto`

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Emails/EmailLogDto.cs
using System;
using Volo.Abp.Application.Dtos;

namespace Acme.EmailSending.Emails;

public class EmailLogDto : AuditedEntityDto<Guid>
{
    public string To { get; set; } = string.Empty;
    public string? From { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsBodyHtml { get; set; }
    public bool IsSent { get; set; }
    public string? ErrorMessage { get; set; }
}
```

Inheriting from `AuditedEntityDto<Guid>` automatically includes `Id`, `CreationTime`, `CreatorId`, `LastModificationTime`, and `LastModifierId` — giving the UI all the audit information it needs.

### Query DTO and Application Service Interface

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Emails/GetEmailLogListDto.cs
using Volo.Abp.Application.Dtos;

namespace Acme.EmailSending.Emails;

public class GetEmailLogListDto : PagedAndSortedResultRequestDto
{
    public string? FilterText { get; set; }
    public bool? IsSent { get; set; }

    public GetEmailLogListDto() { MaxResultCount = 20; }
}
```

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Emails/IEmailAppService.cs
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.EmailSending.Emails;

public interface IEmailAppService : IApplicationService
{
    Task SendAsync(SendEmailDto input);
    Task<EmailLogDto> GetAsync(Guid id);
    Task<PagedResultDto<EmailLogDto>> GetListAsync(GetEmailLogListDto input);
}
```

The interface is deliberately minimal: send, get one, get a filtered list. This follows ABP's recommendation to keep application service interfaces focused and avoid exposing unnecessary operations.

---

## Step 3 — Permissions

ABP's permission system lets you control who can access what. We define two permissions: a parent permission for viewing email logs, and a child permission specifically for sending emails.

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Permissions/EmailSendingPermissions.cs
namespace Acme.EmailSending.Permissions;

public static class EmailSendingPermissions
{
    public const string GroupName = "EmailSending";

    public static class Emails
    {
        public const string Default = GroupName + ".Emails";
        public const string Send = Default + ".Send";
    }
}
```

The hierarchical structure means granting `Emails.Send` implicitly requires `Emails.Default` — you can't send emails without at least being able to see the email section.

Register them in the definition provider:

```csharp
// File: src/Acme.EmailSending.Application.Contracts/Permissions/EmailSendingPermissionDefinitionProvider.cs
using Acme.EmailSending.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Acme.EmailSending.Permissions;

public class EmailSendingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(EmailSendingPermissions.GroupName, L("Permission:EmailSending"));

        var emailsPermission = myGroup.AddPermission(
            EmailSendingPermissions.Emails.Default, L("Permission:Emails"));

        emailsPermission.AddChild(
            EmailSendingPermissions.Emails.Send, L("Permission:Emails.Send"));
    }

    private static LocalizableString L(string name)
        => LocalizableString.Create<EmailSendingResource>(name);
}
```

All display names use `LocalizableString` so they can be translated. The corresponding localization keys go in `src/Acme.EmailSending.Domain.Shared/Localization/EmailSending/en.json`.

---

## Step 4 — Application Layer: EmailAppService

### Adding NuGet Dependencies

First, add the required NuGet packages to the Application project:

```bash
cd src/Acme.EmailSending.Application
abp add-package Volo.Abp.Emailing
dotnet add package Volo.Abp.TextTemplating.Scriban --version 10.1.1
```

Update `EmailSendingApplicationModule` to declare the new module dependencies:

```csharp
// File: src/Acme.EmailSending.Application/EmailSendingApplicationModule.cs
[DependsOn(
    // ... existing dependencies ...
    typeof(AbpEmailingModule),
    typeof(AbpTextTemplatingScribanModule)
)]
public class EmailSendingApplicationModule : AbpModule { ... }
```

### The `EmailAppService` Implementation

This is the core of the feature. The service orchestrates four responsibilities:

1. **Authorization** — checks that the caller has the `Emails.Send` permission
2. **Template rendering** — wraps the email body in ABP's standard HTML layout using `ITemplateRenderer`
3. **Email dispatch** — sends inline or queues as a background job via `IEmailSender`
4. **Audit logging** — persists every attempt (success or failure) as an `EmailLog` entity

```csharp
// File: src/Acme.EmailSending.Application/Emails/EmailAppService.cs
using System;
using System.Threading.Tasks;
using Acme.EmailSending.Permissions;
using Microsoft.Extensions.Logging;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Emailing;
using Volo.Abp.Emailing.Templates;
using Volo.Abp.TextTemplating;

namespace Acme.EmailSending.Emails;

public class EmailAppService : ApplicationService, IEmailAppService
{
    protected IEmailSender EmailSender { get; }
    protected ITemplateRenderer TemplateRenderer { get; }
    protected IEmailLogRepository EmailLogRepository { get; }

    public EmailAppService(
        IEmailSender emailSender,
        ITemplateRenderer templateRenderer,
        IEmailLogRepository emailLogRepository)
    {
        EmailSender = emailSender;
        TemplateRenderer = templateRenderer;
        EmailLogRepository = emailLogRepository;
    }

    public virtual async Task SendAsync(SendEmailDto input)
    {
        await CheckPolicyAsync(EmailSendingPermissions.Emails.Send);

        var body = await RenderEmailBodyAsync(input);

        var emailLog = new EmailLog(
            GuidGenerator.Create(),
            to: input.To,
            subject: input.Subject,
            body: body,
            isBodyHtml: input.IsBodyHtml,
            from: input.From);

        try
        {
            if (input.SendInBackground)
            {
                await EmailSender.QueueAsync(
                    from: input.From ?? string.Empty,
                    to: input.To,
                    subject: input.Subject,
                    body: body,
                    isBodyHtml: input.IsBodyHtml);
            }
            else
            {
                await EmailSender.SendAsync(
                    from: input.From ?? string.Empty,
                    to: input.To,
                    subject: input.Subject,
                    body: body,
                    isBodyHtml: input.IsBodyHtml);
            }

            emailLog.MarkAsSent();
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to send email to {To}", input.To);
            emailLog.MarkAsFailed(ex.Message);
        }

        await EmailLogRepository.InsertAsync(emailLog);
    }

    public virtual async Task<EmailLogDto> GetAsync(Guid id)
    {
        await CheckPolicyAsync(EmailSendingPermissions.Emails.Default);
        var emailLog = await EmailLogRepository.GetAsync(id);
        return ObjectMapper.Map<EmailLog, EmailLogDto>(emailLog);
    }

    public virtual async Task<PagedResultDto<EmailLogDto>> GetListAsync(GetEmailLogListDto input)
    {
        await CheckPolicyAsync(EmailSendingPermissions.Emails.Default);

        var totalCount = await EmailLogRepository.GetCountAsync(
            filterText: input.FilterText, isSent: input.IsSent);

        var items = await EmailLogRepository.GetListAsync(
            skipCount: input.SkipCount,
            maxResultCount: input.MaxResultCount,
            filterText: input.FilterText,
            isSent: input.IsSent);

        return new PagedResultDto<EmailLogDto>(
            totalCount,
            ObjectMapper.Map<List<EmailLog>, List<EmailLogDto>>(items));
    }

    protected virtual async Task<string> RenderEmailBodyAsync(SendEmailDto input)
    {
        if (!input.IsBodyHtml)
        {
            return input.Body;
        }

        // Wrap the body content in ABP's standard HTML layout template
        return await TemplateRenderer.RenderAsync(
            StandardEmailTemplates.Message,
            new { message = input.Body });
    }
}
```

The `RenderEmailBodyAsync` method uses ABP's built-in `StandardEmailTemplates.Message` template, which wraps your content in a proper HTML document structure:

```html
<!DOCTYPE html>
<html lang="en" xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
</head>
<body>
    Your email body content here...
</body>
</html>
```

You can override this layout by replacing the virtual file at `/Volo/Abp/Emailing/Templates/Layout.tpl` — useful for adding brand logos, footers, or custom CSS.

> **`NullEmailSender` in Development:** ABP's startup template already configures `NullEmailSender` in `DEBUG` mode in the Domain module. This means emails in development are written to the application log instead of actually sent. Remove the `#if DEBUG` block in `EmailSendingDomainModule` when you want real emails locally.

---

## Step 5 — EF Core: DbContext & Repository Implementation

### Register `EmailLog` in the DbContext

Add a `DbSet` property for `EmailLog` and call the model-creating extension in `OnModelCreating`:

```csharp
// File: src/Acme.EmailSending.EntityFrameworkCore/EntityFrameworkCore/EmailSendingDbContext.cs

// Add to existing DbSet declarations:
public DbSet<EmailLog> EmailLogs { get; set; }

// Inside OnModelCreating, add:
builder.ConfigureEmailSending();
```

### Model Builder Extension

ABP convention is to keep entity configuration in a dedicated extension method — not directly inside `OnModelCreating`. This makes the configuration reusable and keeps the DbContext class clean.

```csharp
// File: src/Acme.EmailSending.EntityFrameworkCore/EntityFrameworkCore/EmailSendingDbContextModelCreatingExtensions.cs
using Acme.EmailSending.Emails;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Acme.EmailSending.EntityFrameworkCore;

public static class EmailSendingDbContextModelCreatingExtensions
{
    public static void ConfigureEmailSending(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<EmailLog>(b =>
        {
            b.ToTable(EmailSendingConsts.DbTablePrefix + "EmailLogs", EmailSendingConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.To).IsRequired().HasMaxLength(256);
            b.Property(x => x.From).HasMaxLength(256);
            b.Property(x => x.Subject).IsRequired().HasMaxLength(512);
            b.Property(x => x.Body).IsRequired().HasMaxLength(65536);
            b.Property(x => x.ErrorMessage).HasMaxLength(2048);

            b.HasIndex(x => x.IsSent);
            b.HasIndex(x => x.CreationTime);
        });
    }
}
```

`ConfigureByConvention()` automatically maps ABP base class properties (`Id`, `CreationTime`, `CreatorId`, `ConcurrencyStamp`, etc.). The indexes on `IsSent` and `CreationTime` optimize the most common query patterns: filtering by status and ordering by date.

### EF Core Repository Implementation

The repository implementation inherits from `EfCoreRepository` and uses ABP's `WhereIf` LINQ extension to build dynamic queries cleanly:

```csharp
// File: src/Acme.EmailSending.EntityFrameworkCore/Emails/EfCoreEmailLogRepository.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Acme.EmailSending.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Acme.EmailSending.Emails;

public class EfCoreEmailLogRepository :
    EfCoreRepository<EmailSendingDbContext, EmailLog, Guid>,
    IEmailLogRepository
{
    public EfCoreEmailLogRepository(
        IDbContextProvider<EmailSendingDbContext> dbContextProvider)
        : base(dbContextProvider) { }

    public virtual async Task<List<EmailLog>> GetListAsync(
        int skipCount, int maxResultCount,
        string? filterText = null, bool? isSent = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .WhereIf(!filterText.IsNullOrWhiteSpace(),
                x => x.To.Contains(filterText!) || x.Subject.Contains(filterText!))
            .WhereIf(isSent.HasValue, x => x.IsSent == isSent!.Value)
            .OrderByDescending(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? filterText = null, bool? isSent = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .WhereIf(!filterText.IsNullOrWhiteSpace(),
                x => x.To.Contains(filterText!) || x.Subject.Contains(filterText!))
            .WhereIf(isSent.HasValue, x => x.IsSent == isSent!.Value)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }
}
```

Notice the use of `GetCancellationToken(cancellationToken)` — this ABP helper integrates with ABP's cancellation token provider, ensuring proper cancellation propagation across the framework's infrastructure.

---

## Step 6 — HttpApi: REST Controller

The controller delegates everything to the application service. It depends only on `Application.Contracts` (the interface and DTOs) — never on the `Application` project directly. This is a fundamental ABP layering rule that keeps the HTTP API decoupled from the implementation.

```csharp
// File: src/Acme.EmailSending.HttpApi/Controllers/Emails/EmailController.cs
using System;
using System.Threading.Tasks;
using Acme.EmailSending.Emails;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Acme.EmailSending.Controllers.Emails;

[RemoteService]
[Area("app")]
[Route("api/app/email")]
public class EmailController : EmailSendingController, IEmailAppService
{
    private readonly IEmailAppService _emailAppService;

    public EmailController(IEmailAppService emailAppService)
    {
        _emailAppService = emailAppService;
    }

    [HttpPost("send")]
    public virtual Task SendAsync(SendEmailDto input)
        => _emailAppService.SendAsync(input);

    [HttpGet("{id}")]
    public virtual Task<EmailLogDto> GetAsync(Guid id)
        => _emailAppService.GetAsync(id);

    [HttpGet]
    public virtual Task<PagedResultDto<EmailLogDto>> GetListAsync(GetEmailLogListDto input)
        => _emailAppService.GetListAsync(input);
}
```

The `[RemoteService]` attribute integrates the controller with ABP's dynamic API system, and implementing `IEmailAppService` enables ABP's automatic client proxy generation — any ABP client can call these endpoints without writing HTTP code manually.

---

## Step 7 — Web: Razor Pages UI

### Menu Registration

Update `EmailSendingMenuContributor` to add the Emails menu group. The menu items are only visible when the user has the `Emails` permission:

```csharp
// File: src/Acme.EmailSending.Web/Menus/EmailSendingMenuContributor.cs (partial)

if (await authorizationService.IsGrantedAsync(EmailSendingPermissions.Emails.Default))
{
    var emailsMenu = new ApplicationMenuItem(
        EmailSendingMenus.Emails, l["Menu:Emails"], icon: "fas fa-envelope");

    emailsMenu.AddItem(new ApplicationMenuItem(
        EmailSendingMenus.SendEmail, l["Menu:SendEmail"],
        url: "/Emails/Send", icon: "fas fa-paper-plane"));

    emailsMenu.AddItem(new ApplicationMenuItem(
        EmailSendingMenus.EmailLogs, l["Menu:EmailLogs"],
        url: "/Emails/Logs", icon: "fas fa-list"));

    context.Menu.Items.Insert(1, emailsMenu);
}
```

### Send Email Page

The `Send.cshtml` page renders a form with fields for recipient, subject, body, and toggle options for HTML body and background sending. It uses ABP tag helpers (`abp-card`, `abp-input`, `abp-button`) for consistent styling:

```csharp
// File: src/Acme.EmailSending.Web/Pages/Emails/Send.cshtml.cs
public class SendModel : EmailSendingPageModel
{
    [BindProperty]
    public SendEmailDto Input { get; set; } = new();

    public bool? IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }

    private readonly IEmailAppService _emailAppService;

    public SendModel(IEmailAppService emailAppService)
    {
        _emailAppService = emailAppService;
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostSendAsync()
    {
        if (!ModelState.IsValid) return Page();

        try
        {
            await _emailAppService.SendAsync(Input);
            IsSuccess = true;
            Input = new SendEmailDto();
        }
        catch (Exception ex)
        {
            IsSuccess = false;
            ErrorMessage = ex.Message;
        }

        return Page();
    }
}
```

### Email Logs Page

The `Logs.cshtml` page lists all email log entries with filtering by text and status (sent/failed), and simple server-side pagination. Each row shows the recipient, subject, delivery status (green "Sent" or red "Failed" badge), timestamp, and any error message.

---

## Step 8 — Configuration

### Email Settings via `appsettings.json`

For local development, add the SMTP settings under the `Settings` key in `appsettings.json`:

```json
{
  "Settings": {
    "Abp.Mailing.Smtp.Host": "127.0.0.1",
    "Abp.Mailing.Smtp.Port": "25",
    "Abp.Mailing.Smtp.UserName": "",
    "Abp.Mailing.Smtp.Password": "",
    "Abp.Mailing.Smtp.EnableSsl": "false",
    "Abp.Mailing.Smtp.UseDefaultCredentials": "true",
    "Abp.Mailing.DefaultFromAddress": "noreply@acme.com",
    "Abp.Mailing.DefaultFromDisplayName": "Acme Email Sending Demo"
  }
}
```

> **Production:** Use the **Settings** page in the ABP admin UI to change SMTP settings without redeployment. The password is automatically encrypted by `ISettingEncryptionService`.

### Available Settings Reference

| Setting Key | Description | Default |
|-------------|-------------|---------|
| `Abp.Mailing.Smtp.Host` | SMTP server hostname or IP | `127.0.0.1` |
| `Abp.Mailing.Smtp.Port` | SMTP port | `25` |
| `Abp.Mailing.Smtp.UserName` | SMTP username | _(empty)_ |
| `Abp.Mailing.Smtp.Password` | SMTP password (**encrypted**) | _(empty)_ |
| `Abp.Mailing.Smtp.EnableSsl` | Use SSL/TLS | `false` |
| `Abp.Mailing.Smtp.UseDefaultCredentials` | Use OS default credentials | `true` |
| `Abp.Mailing.DefaultFromAddress` | Default sender address | _(empty)_ |
| `Abp.Mailing.DefaultFromDisplayName` | Default sender display name | _(empty)_ |

### How the Setting System Works

ABP's setting system resolves values from multiple providers with a defined priority order: Global → Tenant → User. The `appsettings.json` values serve as the global defaults. When you use the Settings Management UI, values are stored in the database and override the file-based defaults. This means:

1. **Development:** Settings come from `appsettings.json`
2. **Production:** An admin changes them from the UI → stored in DB → takes priority
3. **Multi-tenant:** Each tenant can have its own SMTP server configured

---

## Running the Application

### 1. Build the Solution

```bash
dotnet build
```

### 2. Create/Update the Database

Run the DbMigrator to apply EF Core migrations and seed initial data:

```bash
cd src/Acme.EmailSending.DbMigrator
dotnet run
```

### 3. Run the Web Application

```bash
cd src/Acme.EmailSending.Web
dotnet run
```

Open your browser and navigate to `https://localhost:44317`.

> **Default credentials:** `admin` / `1q2w3E*`

### 4. Try the Email Feature

1. Log in as `admin`.
2. Navigate to **Emails → Send Email** in the top menu.
3. Fill in the **To**, **Subject**, and **Body** fields and click **Send Email**.
4. In `DEBUG` mode, the email is written to the application log (console) rather than sent via SMTP — look for log lines from `NullEmailSender`.
5. Navigate to **Emails → Email Logs** to see the sent entry in the audit table.

---

## Conclusion

In this article you built a fully layered ABP Framework email feature that:

- **Domain layer** — defines an `EmailLog` aggregate root with proper invariants and domain methods, plus a clean `IEmailLogRepository` interface
- **Application.Contracts** — exposes `IEmailAppService` with validated DTOs and hierarchical permissions
- **Application layer** — implements `EmailAppService` using `IEmailSender` and `ITemplateRenderer`, with transparent support for both inline and background-job delivery
- **EF Core layer** — persists email audit records with optimized indexes and ABP conventions
- **HttpApi** — exposes REST endpoints decoupled from the implementation layer
- **Web** — provides Razor Pages for composing emails and browsing the audit log, with permission-gated menus

### Next Steps

- **MailKit Integration:** Replace the built-in SMTP client with the MailKit package (`Volo.Abp.MailKit`) for better SSL/TLS support and modern protocol features. See the [MailKit Integration docs](https://abp.io/docs/latest/framework/infrastructure/mail-kit).
- **Custom Email Templates:** Override the standard ABP templates or define your own using the [Text Templating](https://abp.io/docs/latest/framework/infrastructure/text-templating) system for rich branded emails.
- **File Attachments:** Extend `SendEmailDto` with a `List<EmailAttachment>` and pass it via `AdditionalEmailSendingArgs`.
- **Email Queue Monitoring:** Use ABP's Background Jobs dashboard to monitor queued emails and view failures.

---

## References

- [ABP Emailing Documentation](https://abp.io/docs/latest/framework/infrastructure/emailing)
- [ABP MailKit Integration](https://abp.io/docs/latest/framework/infrastructure/mail-kit)
- [ABP Text Templating](https://abp.io/docs/latest/framework/infrastructure/text-templating)
- [ABP Background Jobs](https://abp.io/docs/latest/framework/infrastructure/background-jobs)
- [ABP Setting System](https://abp.io/docs/latest/framework/infrastructure/settings)
- [ABP Framework Documentation](https://abp.io/docs/latest/)
