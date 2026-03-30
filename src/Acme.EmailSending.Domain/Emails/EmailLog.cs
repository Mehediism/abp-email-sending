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

    protected EmailLog()
    {
    }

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
