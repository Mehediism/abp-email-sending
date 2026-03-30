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
