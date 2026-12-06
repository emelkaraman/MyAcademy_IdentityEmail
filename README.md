# Postane · Identity Email

Postane is an internal messaging app I built for the MY Akademi .NET Bootcamp. Users verify their accounts and exchange messages inside the app. Email is used for account verification and password reset.

## Features

- **Account security** · Six-digit email verification with resend, persistent sign-in, and temporary lockout after repeated failed attempts.
- **Messaging** · Searchable inbox and sent folders, recipient validation, message details, replies, forwarding, and read status.
- **Personal mailbox** · Drafts, stars, labels, and a trash folder with restore and permanent delete. Removing a message from your mailbox leaves the other person's copy available to them.
- **Profile** · Edit your name, upload a profile photo, change your password, or request a reset link.
- **Dashboard** · Six mailbox counters, seven days of message activity, and a chart showing read and unread messages.

## Tech stack

.NET 10, ASP.NET Core MVC and Identity, Entity Framework Core, SQL Server, MailKit, MimeKit, Razor, Bootstrap 5, JavaScript, and Chart.js.

## Getting started

You'll need the .NET 10 SDK, a SQL Server instance, and SMTP credentials to test email delivery. From the repository root, run the following in PowerShell.

```powershell
$project = "MyAcademy_IdentityEmail/MyAcademy_IdentityEmail.csproj"

dotnet restore $project
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=Postane;Trusted_Connection=True;TrustServerCertificate=True" --project $project

dotnet user-secrets set "Smtp:Host" "smtp.example.com" --project $project
dotnet user-secrets set "Smtp:Port" "587" --project $project
dotnet user-secrets set "Smtp:Email" "sender@example.com" --project $project
dotnet user-secrets set "Smtp:Password" "<your SMTP password>" --project $project
```

Replace the SQL Server connection string and SMTP placeholders with your own settings. If your SMTP provider requires an app password, use it for `Smtp:Password`. User Secrets keeps local development credentials outside the repository.

If you don't have the EF Core CLI, install it with `dotnet tool install --global dotnet-ef --version 10.0.15`. Then apply the migrations and start the app.

```powershell
dotnet ef database update --project $project
dotnet run --project $project --launch-profile https
```

In Visual Studio, you can apply migrations with `Update-Database` in the Package Manager Console. Once the app is running, create and verify two accounts to try sending, replying to, and restoring messages.

### Password reset links

In development, Postane builds reset links from the local app address. Open links that use `localhost` on the computer running the app. For a deployed instance, set `Smtp:PublicBaseUrl` to the app's public HTTPS address and store database and SMTP credentials in the hosting environment's secret configuration.

## Where to start in the code

| File | Responsibility |
| --- | --- |
| [MessageController](MyAcademy_IdentityEmail/Controllers/MessageController.cs) | Inbox, sent mail, search, message details, replies, and sending |
| [MessageController.Mailbox](MyAcademy_IdentityEmail/Controllers/MessageController.Mailbox.cs) | Drafts, personal mailbox actions, and dashboard statistics |
| [MessageController.Profile](MyAcademy_IdentityEmail/Controllers/MessageController.Profile.cs) | Profile editing, photos, and password changes |
| [PasswordController](MyAcademy_IdentityEmail/Controllers/PasswordController.cs) and [SmtpMailService](MyAcademy_IdentityEmail/Services/SmtpMailService.cs) | Password reset links and email delivery |
| [Migrations](MyAcademy_IdentityEmail/Migrations) | SQL Server schema and database upgrades |
