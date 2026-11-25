using Microsoft.IdentityModel.Tokens;
using Microsoft.Reporting.NETCore;
using QRCoder;
using System;
using System.Collections.Generic;
using System.IO;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DDKit;

/// <summary>SMTP server settings used to send a message.</summary>
public sealed class SmtpEmailOptions
{
    /// <summary>Gets or sets the SMTP server host name.</summary>
    public string Host { get; set; } = string.Empty;

    /// <summary>Gets or sets the SMTP server port.</summary>
    public int Port { get; set; } = 25;

    /// <summary>Gets or sets whether the connection uses SSL/TLS.</summary>
    public bool EnableSsl { get; set; }

    /// <summary>Gets or sets whether default network credentials are used.</summary>
    public bool UseDefaultCredentials { get; set; }

    /// <summary>Gets or sets the credentials used when default credentials are disabled.</summary>
    public NetworkCredential? Credentials { get; set; }
}

/// <summary>Sends caller-composed mail messages through a configured SMTP server.</summary>
public interface IEmailService
{
    /// <summary>Sends a message using the supplied SMTP settings.</summary>
    /// <param name="message">The message, including sender, recipients, body, and optional attachments.</param>
    /// <param name="options">SMTP host, port, TLS, and authentication settings.</param>
    /// <param name="cancellationToken">A token used to cancel the send operation.</param>
    /// <returns>A task that represents the asynchronous send operation.</returns>
    Task SendAsync(MailMessage message, SmtpEmailOptions options, CancellationToken cancellationToken = default);
}

/// <summary>Generates PDF files from caller-supplied RDLC reports.</summary>
public interface IPdfReportService
{
    /// <summary>Renders an RDLC report to a PDF file in the supplied output folder.</summary>
    /// <param name="rdlcPath">The full path to the RDLC report definition.</param>
    /// <param name="dataSources">The data sources required by the report definition.</param>
    /// <param name="outputFolder">The folder in which the PDF will be created.</param>
    /// <param name="outputFileName">An optional output name. A timestamped name is generated when omitted.</param>
    /// <param name="cancellationToken">A token used to cancel file output.</param>
    /// <returns>The full path to the generated PDF file.</returns>
    Task<string> GeneratePdfAsync(
        string rdlcPath,
        IEnumerable<ReportDataSource> dataSources,
        string outputFolder,
        string? outputFileName = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Creates JWTs from caller-defined claims and cryptographically random tokens.</summary>
public interface IEncodingUtilityService
{
    /// <summary>Creates a signed JWT using exactly the claims supplied by the caller.</summary>
    /// <param name="claims">The complete set of claims to include in the token.</param>
    /// <param name="signingKey">A UTF-8 symmetric signing key of at least 256 bits.</param>
    /// <param name="issuer">The token issuer.</param>
    /// <param name="audience">The token audience.</param>
    /// <param name="expiresUtc">The token expiration instant in UTC.</param>
    /// <returns>The serialized signed JWT.</returns>
    string CreateJwtToken(IEnumerable<Claim> claims, string signingKey, string issuer, string audience, DateTime expiresUtc);

    /// <summary>Generates a cryptographically random numeric one-time password.</summary>
    /// <param name="length">The number of decimal digits.</param>
    /// <returns>A numeric one-time password.</returns>
    string GenerateOtp(int length = 6);

    /// <summary>Generates a cryptographically random Base64 refresh token.</summary>
    /// <param name="byteLength">The number of random bytes used to create the token.</param>
    /// <returns>A Base64-encoded random token.</returns>
    string GenerateRefreshToken(int byteLength = 32);
}

/// <summary>Converts times using a caller-selected time zone.</summary>
public interface ITimeZoneService
{
    /// <summary>Converts a UTC instant to the supplied time zone.</summary>
    /// <param name="utcTime">The instant to convert.</param>
    /// <param name="timeZone">The destination time zone, including its daylight-saving rules.</param>
    /// <returns>The same instant represented with the destination time zone's offset.</returns>
    DateTimeOffset FromUtc(DateTimeOffset utcTime, TimeZoneInfo timeZone);

    /// <summary>Converts a wall-clock time in the supplied time zone to UTC.</summary>
    /// <param name="localTime">The local wall-clock value; its <see cref="DateTime.Kind"/> is ignored.</param>
    /// <param name="timeZone">The source time zone, including its daylight-saving rules.</param>
    /// <returns>The UTC instant corresponding to the local wall-clock value.</returns>
    DateTimeOffset ToUtc(DateTime localTime, TimeZoneInfo timeZone);
}

/// <summary>Generates QR codes using caller-provided content and sizing.</summary>
public interface IQrCodeService
{
    /// <summary>Creates a PNG QR code data URI.</summary>
    /// <param name="content">The text encoded in the QR code.</param>
    /// <param name="pixelsPerModule">The number of pixels used for each QR module.</param>
    /// <returns>A PNG data URI suitable for an image source.</returns>
    string CreatePngDataUri(string content, int pixelsPerModule = 20);
}

/// <summary>Default implementation of <see cref="IEmailService"/>.</summary>
public sealed class EmailService : IEmailService
{
    /// <inheritdoc />
    public async Task SendAsync(MailMessage message, SmtpEmailOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Host);
        if (options.Port is < 1 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(options), "The SMTP port must be between 1 and 65535.");

        using var smtp = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = options.EnableSsl,
            UseDefaultCredentials = options.UseDefaultCredentials
        };

        if (!options.UseDefaultCredentials && options.Credentials is not null)
            smtp.Credentials = options.Credentials;

        await smtp.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Default implementation of <see cref="IPdfReportService"/>.</summary>
public sealed class PdfReportService : IPdfReportService
{
    /// <inheritdoc />
    public async Task<string> GeneratePdfAsync(
        string rdlcPath,
        IEnumerable<ReportDataSource> dataSources,
        string outputFolder,
        string? outputFileName = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rdlcPath);
        ArgumentNullException.ThrowIfNull(dataSources);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFolder);
        if (!File.Exists(rdlcPath))
            throw new FileNotFoundException("The RDLC report file was not found.", rdlcPath);

        string fileName = GetPdfFileName(outputFileName);
        string fullOutputFolder = Path.GetFullPath(outputFolder);
        Directory.CreateDirectory(fullOutputFolder);

        cancellationToken.ThrowIfCancellationRequested();
        byte[] pdfBytes;
        using (var report = new LocalReport { ReportPath = rdlcPath })
        {
            foreach (var dataSource in dataSources)
            {
                ArgumentNullException.ThrowIfNull(dataSource);
                report.DataSources.Add(dataSource);
            }

            pdfBytes = report.Render("PDF");
        }

        string outputPath;
        for (long suffix = 0; ; suffix++)
        {
            outputPath = GetAvailableFilePath(fullOutputFolder, fileName, suffix);
            FileStream stream;
            try
            {
                stream = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            }
            catch (IOException) when (File.Exists(outputPath))
            {
                continue;
            }

            try
            {
                await using (stream.ConfigureAwait(false))
                {
                    await stream.WriteAsync(pdfBytes, cancellationToken).ConfigureAwait(false);
                }
                return outputPath;
            }
            catch
            {
                File.Delete(outputPath);
                throw;
            }
        }
    }

    private static string GetPdfFileName(string? outputFileName)
    {
        string fileName = string.IsNullOrWhiteSpace(outputFileName)
            ? $"Report_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf"
            : outputFileName.Trim();

        if (!string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
            throw new ArgumentException("The output file name must not contain a directory path.", nameof(outputFileName));

        if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            fileName += ".pdf";

        return fileName;
    }

    private static string GetAvailableFilePath(string folder, string fileName, long suffix)
    {
        string candidate = suffix == 0
            ? fileName
            : $"{Path.GetFileNameWithoutExtension(fileName)}.{suffix}{Path.GetExtension(fileName)}";
        return Path.Combine(folder, candidate);
    }
}

/// <summary>Default implementation of <see cref="IEncodingUtilityService"/>.</summary>
public sealed class EncodingUtilityService : IEncodingUtilityService
{
    /// <inheritdoc />
    public string CreateJwtToken(IEnumerable<Claim> claims, string signingKey, string issuer, string audience, DateTime expiresUtc)
    {
        ArgumentNullException.ThrowIfNull(claims);
        ArgumentException.ThrowIfNullOrWhiteSpace(signingKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);
        if (expiresUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("The token expiration must be specified in UTC.", nameof(expiresUtc));

        byte[] keyBytes = Encoding.UTF8.GetBytes(signingKey);
        if (keyBytes.Length < 32)
            throw new ArgumentException("The signing key must contain at least 32 UTF-8 bytes.", nameof(signingKey));

        var token = new JwtSecurityToken(
            issuer,
            audience,
            claims.ToArray(),
            expires: expiresUtc,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <inheritdoc />
    public string GenerateOtp(int length = 6)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        return string.Create(length, 0, static (digits, _) =>
        {
            for (int i = 0; i < digits.Length; i++)
                digits[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
        });
    }

    /// <inheritdoc />
    public string GenerateRefreshToken(int byteLength = 32)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(byteLength);
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteLength));
    }
}

/// <summary>Default implementation of <see cref="ITimeZoneService"/>.</summary>
public sealed class TimeZoneService : ITimeZoneService
{
    /// <inheritdoc />
    public DateTimeOffset FromUtc(DateTimeOffset utcTime, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        return TimeZoneInfo.ConvertTime(utcTime, timeZone);
    }

    /// <inheritdoc />
    public DateTimeOffset ToUtc(DateTime localTime, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        DateTime unspecifiedLocalTime = DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(unspecifiedLocalTime, timeZone));
    }
}

/// <summary>Default implementation of <see cref="IQrCodeService"/>.</summary>
public sealed class QrCodeService : IQrCodeService
{
    /// <inheritdoc />
    public string CreatePngDataUri(string content, int pixelsPerModule = 20)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelsPerModule);

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        byte[] pngBytes = new PngByteQRCode(data).GetGraphic(pixelsPerModule);
        return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
    }
}
