using System.Data;
using System.Net.Mail;
using System.Security.Claims;
using DDKit;
using DDKit.Generated;
using DevDailyKitMvcDemo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Reporting.NETCore;

namespace DevDailyKitMvcDemo.Controllers;

public sealed class DashboardController : Controller
{
    private readonly IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> _kit;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDDKit<GeneratedAppSettingsSection, GeneratedEnvSection> kit,
        IStringLocalizer<SharedResource> localizer,
        IWebHostEnvironment environment,
        ILogger<DashboardController> logger)
    {
        _kit = kit;
        _localizer = localizer;
        _environment = environment;
        _logger = logger;
    }

    public IActionResult Index()
    {
        var people = new List<DemoPerson>
        {
            new() { Id = 101, Name = "Ada Lovelace", Email = "ada@example.test" },
            new() { Id = 102, Name = "Grace Hopper", Email = "grace@example.test" },
            new() { Id = 103, Name = "Katherine Johnson", Email = "katherine@example.test" },
            new() { Id = 104, Name = "Alan Turing", Email = "alan@example.test" }
        };

        DataTable peopleTable = _kit.dataTable.ToDataTable(people, "DemoPeople");
        List<DemoPersonInput> mappedPeople = _kit.mapper.MapList<DemoPerson, DemoPersonInput>(people);
        PageWindow pageWindow = _kit.paging.Normalize(pageNumber: 2, pageSize: 2);
        PagedResult<DemoPerson> pagedPeople = _kit.paging.Paginate(people, pageWindow.PageNumber, pageWindow.PageSize);
        string htmlInput = "<strong>Welcome & enjoy the toolkit</strong>";
        DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
        TimeZoneInfo userTimeZone = TimeZoneInfo.Local;

        _kit.sessionCookie.SetSession("demo-visit", "Session storage is active for this browser.");
        string? themeCookie = _kit.sessionCookie.GetCookie("DDKitDemoTheme");
        _kit.sessionCookie.SetCookie("DDKitDemoTheme", "light", new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.AddDays(1)
        });

        var jwtClaims = new[]
        {
            new Claim("sub", "demo-user-42"),
            new Claim("tenant", "sample-tenant")
        };
        IJwtConfiguration jwtConfiguration = _kit.appSettings.JwtConfig;
        _kit.appSettings.JwtConfig.Issuer = "mynewDemoApp";
        _kit.SaveAppSettingsAsync();//this will save new value in the appsettings.json file 

        JwtConfiguration newJwt = new JwtConfiguration();
        newJwt.SigningKey = "jwtConfiguration.SigningKey.Demo-2026.useCase";
        newJwt.Issuer = "MyDemoApp";
        newJwt.Audience = jwtConfiguration.Audience;
        newJwt.ExpiryMinutes = jwtConfiguration.ExpiryMinutes;



        string jwt = _kit.encoding.CreateJwtToken(jwtClaims, newJwt);
        string expiredToken = _kit.encoding.CreateJwtToken(
            jwtClaims,
            jwtConfiguration.SigningKey,
            jwtConfiguration.Issuer,
            jwtConfiguration.Audience,
            DateTime.UtcNow.AddMinutes(-1));
        ClaimsPrincipal expiredPrincipal = _kit.encoding.GetPrincipalFromExpiredToken(expiredToken, jwtConfiguration);
        string protectedPreview = _kit.encoding.Protect("demo-value=42");
        string unprotectedPreview = _kit.encoding.Unprotect(protectedPreview);

        var viewModel = new DemoDashboardViewModel
        {
            AppName = _kit.appSettings.AppName,
            EnvironmentLabel = _kit.env.DDKIT_DEMO_LABEL,
            JwtIssuer = jwtConfiguration.Issuer,
            JwtAudience = jwtConfiguration.Audience,
            JwtExpiryMinutes = jwtConfiguration.ExpiryMinutes,
            SmtpHost = _kit.appSettings.SmtpConfig.Host,
            SmtpPort = _kit.appSettings.SmtpConfig.Port,
            SessionValue = _kit.sessionCookie.GetSession<string>("demo-visit") ?? "No session value",
            ThemeCookie = themeCookie,
            HtmlInput = htmlInput,
            HtmlEncoded = _kit.html.FormatHTML(htmlInput),
            HtmlDecoded = _kit.html.ParseHTML("Tom &amp; Jerry"),
            LocalizedOrderStatuses = _kit.enums.GetOptions<DemoOrderStatus>(_localizer),
            PageWindow = pageWindow,
            PagedProducts = new PagedResult<string>(pagedPeople.Items.Select(person => person.Name).ToList(),
                pageWindow.PageNumber, pageWindow.PageSize, people.Count, (int)Math.Ceiling(people.Count / (double)pageWindow.PageSize)),
            JsonOutput = _kit.json.Serialize(new { Message = "Hello from DDKit", Items = people.Count }),
            MappedPeople = mappedPeople,
            PeopleTable = peopleTable,
            JwtPreview = jwt,
            ExpiredTokenPrincipal = $"Validated {expiredPrincipal.Claims.Count()} claims; token expiration was ignored.",
            ProtectedPreview = protectedPreview,
            UnprotectedPreview = unprotectedPreview,
            MediaImagePath = _kit.sessionCookie.GetSession<string>("demo-media-path"),
            MediaStatus = TempData["MediaStatus"]?.ToString() ?? "Choose a local image to try saving it beneath wwwroot.",
            Otp = _kit.encoding.GenerateOtp(),
            RefreshTokenPreview = _kit.encoding.GenerateRefreshToken(),
            CurrentUtc = nowUtc,
            LocalTime = _kit.timeZones.FromUtc(nowUtc, userTimeZone),
            TimeZoneDisplayName = userTimeZone.DisplayName,
            QrCodeDataUri = _kit.qrCodes.CreatePngDataUri("https://example.com/devdailykit-demo"),
            EmailStatus = TempData["EmailStatus"]?.ToString() ?? "Email is opt-in. Enter your own SMTP settings below to send a real message.",
            PdfStatus = TempData["PdfStatus"]?.ToString() ?? "Generate a sample PDF using the included RDLC file.",
            Comparisons = new[]
            {
                new DemoServiceComparison("Typed configuration", "AppName from appsettings.json", "string? appName = configuration[\"AppName\"]", "string appName = _kit.appSettings.AppName", $"AppName = { _kit.appSettings.AppName }", "blue"),
                new DemoServiceComparison("DataTable conversion", "4 people · Id, Name, Email", "var table = new DataTable();\ntable.Columns.Add(\"Id\", typeof(int));\ntable.Columns.Add(\"Name\");\nforeach (var person in people)\n    table.Rows.Add(person.Id, person.Name);", "DataTable table = _kit.dataTable.ToDataTable(people, \"People\");", $"{peopleTable.Rows.Count} rows · {peopleTable.Columns.Count} columns", "cyan"),
                new DemoServiceComparison("Object mapping", "DemoPerson → DemoPersonInput", "var mapped = people.Select(person => new DemoPersonInput\n{\n    Id = person.Id,\n    Name = person.Name,\n    Email = person.Email\n}).ToList();", "List<DemoPersonInput> mapped =\n    _kit.mapper.MapList<DemoPerson, DemoPersonInput>(people);", $"Mapped: {string.Join(", ", mappedPeople.Select(person => person.Name))}", "violet"),
                new DemoServiceComparison("Session and cookie", "Store session text and theme=light", "HttpContext.Session.SetString(\"demo-visit\", value);\nHttpContext.Response.Cookies.Append(\"theme\", \"light\");", "_kit.sessionCookie.SetSession(\"demo-visit\", value);\n_kit.sessionCookie.SetCookie(\"theme\", \"light\");", "Session value is available; theme cookie is set for the browser.", "green"),
                new DemoServiceComparison("HTML encoding", htmlInput, "string safe = WebUtility.HtmlEncode(input);", "string safe = _kit.html.FormatHTML(input);", _kit.html.FormatHTML(htmlInput), "orange"),
                new DemoServiceComparison("Localized enums", "Order statuses · English resource strings", "var labels = Enum.GetValues<DemoOrderStatus>()\n    .Select(status => localizer[$\"OrderStatus_{status}\"].Value);", "var labels = _kit.enums\n    .GetOptions<DemoOrderStatus>(localizer);", string.Join(" · ", _kit.enums.GetOptions<DemoOrderStatus>(_localizer).Select(option => option.DisplayName)), "pink"),
                new DemoServiceComparison("JWT creation", "Generated JwtConfig · caller-built claims", "var token = new JwtSecurityToken(\n    issuer, audience, claims, expires,\n    new SigningCredentials(key, SecurityAlgorithms.HmacSha256));\nstring jwt = new JwtSecurityTokenHandler().WriteToken(token);", "string jwt = _kit.encoding.CreateJwtToken(\n    claims, _kit.appSettings.JwtConfig);", "Signed JWT created with exactly the two caller-supplied claims and generated settings.", "red"),
                new DemoServiceComparison("JSON serialization", "Small message with item count", "string json = JsonSerializer.Serialize(\n    new { Message = \"Hello from DDKit\", Items = people.Count });", "string json = _kit.json.Serialize(\n    new { Message = \"Hello from DDKit\", Items = people.Count });", _kit.json.Serialize(new { Message = "Hello from DDKit", Items = people.Count }), "blue"),
                new DemoServiceComparison("Pagination", "Page 2 · 2 items per page", "var page = people.Skip(2).Take(2).ToList();", "var page = _kit.paging.Paginate(\n    people, pageNumber: 2, pageSize: 2);", string.Join(" · ", pagedPeople.Items.Select(person => person.Name)), "cyan"),
                new DemoServiceComparison("Time-zone conversion", $"UTC instant · {userTimeZone.DisplayName}", "DateTimeOffset local = TimeZoneInfo.ConvertTime(\n    utcInstant, userTimeZone);", "DateTimeOffset local = _kit.timeZones\n    .FromUtc(utcInstant, userTimeZone);", nowUtc.ToString("u") + " → " + _kit.timeZones.FromUtc(nowUtc, userTimeZone).ToString("yyyy-MM-dd HH:mm:ss zzz"), "violet"),
                new DemoServiceComparison("OTP and refresh token", "6-digit OTP · 32 random token bytes", "RandomNumberGenerator.GetInt32(0, 10)\n// Generate each digit; fill token bytes with\n// RandomNumberGenerator.Fill(bytes).", "string otp = _kit.encoding.GenerateOtp();\nstring token = _kit.encoding.GenerateRefreshToken();", $"OTP: {_kit.encoding.GenerateOtp()} · refresh token generated (32 bytes)", "green"),
                new DemoServiceComparison("QR image", "https://example.com/devdailykit-demo", "No QR encoder is included in the .NET base class library.\nUse a QR-code package and encode its PNG bytes.", "string dataUri = _kit.qrCodes\n    .CreatePngDataUri(content, pixelsPerModule: 20);", "PNG data URI generated and displayed below.", "orange"),
                new DemoServiceComparison("RDLC to PDF", "Included RDLC · caller-selected folder/name", "using var report = new LocalReport { ReportPath = rdlcPath };\nbyte[] pdf = report.Render(\"PDF\");\nawait File.WriteAllBytesAsync(outputPath, pdf);", "string path = await _kit.pdfReports.GeneratePdfAsync(\n    rdlcPath, dataSources, outputFolder, outputFileName);", "Use the Generate PDF action below to create and open the sample report.", "pink"),
                new DemoServiceComparison("SMTP email", "Generated SmtpConfig or caller-owned settings", "using var smtp = new SmtpClient(host, port);\nsmtp.Credentials = credentials;\nawait smtp.SendMailAsync(message);", "await _kit.email.SendAsync(message,\n    _kit.appSettings.SmtpConfig);", "Not sent automatically; opt in below to use generated localhost settings or your own SMTP settings.", "red"),
                new DemoServiceComparison("Expired JWT validation", "Expired token · signature, issuer, and audience checked", "var principal = handler.ValidateToken(token,\n    validationParameters, out _);", "ClaimsPrincipal principal = _kit.encoding\n    .GetPrincipalFromExpiredToken(token, jwtConfig);", "Live sample: " + expiredPrincipal.Claims.Count() + " claims validated after expiration.", "violet"),
                new DemoServiceComparison("Data Protection", "Protect and restore demo-value=42", "var protector = provider.CreateProtector(purpose);\nstring token = protector.Protect(value);\nstring value = protector.Unprotect(token);", "string token = _kit.encoding.Protect(value);\nstring value = _kit.encoding.Unprotect(token);", "Protected value round-tripped: " + unprotectedPreview, "orange"),
                new DemoServiceComparison("Media storage", "Upload a local image · save beneath wwwroot", "Directory.CreateDirectory(folder);\nawait using var stream = File.Create(path);\nawait image.CopyToAsync(stream);", "string url = await _kit.media.SaveImageAsync(\n    \"DemoUploads\", imageFile, oldImageUrl);", "Use the upload control below to exercise save and delete.", "green")
            }
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendEmail(EmailDemoInput input)
    {
        if (input.UseConfiguredSettings)
            ModelState.Remove(nameof(input.Host));

        if (!ModelState.IsValid)
        {
            TempData["EmailStatus"] = "Please provide a valid SMTP host, sender, recipient, subject, and body.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            using var message = new MailMessage(input.From, input.To, input.Subject, input.Body)
            {
                IsBodyHtml = true
            };

            if (input.Attachment is { Length: > 0 })
            {
                var attachmentStream = new MemoryStream();
                await input.Attachment.CopyToAsync(attachmentStream, HttpContext.RequestAborted);
                attachmentStream.Position = 0;
                message.Attachments.Add(new Attachment(attachmentStream, Path.GetFileName(input.Attachment.FileName)));
            }

            ISmtpEmailConfiguration smtpSettings = input.UseConfiguredSettings
                ? _kit.appSettings.SmtpConfig
                : new SmtpEmailOptions
                {
                    Host = input.Host,
                    Port = input.Port,
                    EnableSsl = input.EnableSsl,
                    UserName = input.UserName,
                    Password = input.Password
                };

            await _kit.email.SendAsync(message, smtpSettings, HttpContext.RequestAborted);

            TempData["EmailStatus"] = "Email sent successfully.";
        }
        catch (Exception exception) when (exception is SmtpException or IOException or ArgumentException)
        {
            _logger.LogError(exception, "The DevDailyKit email demo failed to send the message.");
            TempData["EmailStatus"] = $"Email send failed: {exception.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImage(IFormFile? imageFile)
    {
        if (imageFile is null || imageFile.Length == 0 || !imageFile.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            TempData["MediaStatus"] = "Choose a non-empty image file to upload.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            string? oldImagePath = _kit.sessionCookie.GetSession<string>("demo-media-path");
            string imagePath = await _kit.media.SaveImageAsync("DemoUploads", imageFile, oldImagePath, HttpContext.RequestAborted);
            _kit.sessionCookie.SetSession("demo-media-path", imagePath);
            TempData["MediaStatus"] = "Image saved beneath wwwroot: " + imagePath;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            _logger.LogError(exception, "The DevDailyKit media demo failed to save an image.");
            TempData["MediaStatus"] = $"Image save failed: {exception.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage()
    {
        string? imagePath = _kit.sessionCookie.GetSession<string>("demo-media-path");
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            TempData["MediaStatus"] = "There is no demo image to delete.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            bool deleted = await _kit.media.DeleteImageAsync(imagePath, HttpContext.RequestAborted);
            _kit.sessionCookie.RemoveSession("demo-media-path");
            TempData["MediaStatus"] = deleted ? "Demo image deleted." : "The saved demo image was already missing.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            _logger.LogError(exception, "The DevDailyKit media demo failed to delete an image.");
            TempData["MediaStatus"] = $"Image deletion failed: {exception.Message}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GeneratePdf(string? outputFileName)
    {
        string reportPath = Path.Combine(_environment.WebRootPath, "Reports", "TestReport.rdlc");
        string outputFolder = Path.Combine(_environment.WebRootPath, "Downloads");
        var reportRows = new[]
        {
            new { Id = 1, Name = "Ada Lovelace", Description = "Mathematician and computing pioneer" },
            new { Id = 2, Name = "Grace Hopper", Description = "Computer scientist and US Navy rear admiral" },
            new { Id = 3, Name = "Katherine Johnson", Description = "Mathematician and NASA contributor" }
        };

        try
        {
            string pdfPath = await _kit.pdfReports.GeneratePdfAsync(
                reportPath,
                new[] { new ReportDataSource("DataSet1", reportRows) },
                outputFolder,
                outputFileName,
                HttpContext.RequestAborted);

            string relativePath = Path.GetRelativePath(_environment.WebRootPath, pdfPath)
                .Replace(Path.DirectorySeparatorChar, '/');
            TempData["PdfStatus"] = $"PDF generated: {relativePath}";
            TempData["PdfUrl"] = relativePath;
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or InvalidOperationException)
        {
            _logger.LogError(exception, "The DevDailyKit PDF demo failed to generate a report.");
            TempData["PdfStatus"] = $"PDF generation failed: {exception.Message}";
        }

        return RedirectToAction(nameof(Index));
    }
}
