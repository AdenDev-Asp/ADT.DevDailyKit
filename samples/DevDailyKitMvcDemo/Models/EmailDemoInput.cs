using System.ComponentModel.DataAnnotations;

namespace DevDailyKitMvcDemo.Models;

public sealed class EmailDemoInput
{
    public bool UseConfiguredSettings { get; set; }

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string? UserName { get; set; }

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required, EmailAddress]
    public string From { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string To { get; set; } = string.Empty;

    [Required]
    public string Subject { get; set; } = "DevDailyKit MVC demo";

    [Required]
    public string Body { get; set; } = "This message was sent from the DevDailyKit MVC demo.";

    public IFormFile? Attachment { get; set; }
}
