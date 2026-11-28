# DevDailyKit MVC live demo

This small ASP.NET Core MVC app runs the services exposed by `IDDKit` on one dashboard. It intentionally has no authentication and does not send email unless you submit the SMTP form.

## Run

From this directory:

```powershell
dotnet run
```

Open the local URL printed by ASP.NET Core. The project references the DevDailyKit library and source generator in `F:\DevProjects\Labs\Nuget_DevDailyKit`, so changes to that local toolkit are reflected when you rebuild this demo.

The included sample RDLC file generates a PDF under `wwwroot\Downloads`. The email section only sends when explicitly submitted; it can use the generated `SmtpConfig` sample or settings you enter. Any SMTP username/password are used only for that request and are not persisted. The demo JWT uses a clearly marked sample key in `appsettings.json`; never use it for a real application.

## Demonstrated services

- Generated `appSettings` and `.env` values
- `dataTable`, `mapper`, `sessionCookie`, and `html`
- `enums` using `IStringLocalizer` resources
- `encoding` (caller-created JWT claims, generated JWT settings, expired-token validation, data protection, OTP, refresh token)
- `pdfReports` (caller-selected output name and folder)
- `email` (generated or caller-defined SMTP settings, explicit opt-in send and optional attachment)
- `media` (upload and delete images under `wwwroot`)
- `paging`, `json`, `timeZones`, and `qrCodes`

The dashboard uses in-memory sample data; it does not require or connect to a database.
