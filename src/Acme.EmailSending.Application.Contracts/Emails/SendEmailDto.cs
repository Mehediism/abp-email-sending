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
