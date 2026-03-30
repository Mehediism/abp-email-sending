using System;
using System.Threading.Tasks;
using Acme.EmailSending.Permissions;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Emailing;
using Volo.Abp.Emailing.Templates;
using Volo.Abp.ObjectMapping;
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
            Logger.LogError(ex, "Failed to send email to {To} with subject {Subject}", input.To, input.Subject);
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
            filterText: input.FilterText,
            isSent: input.IsSent);

        var items = await EmailLogRepository.GetListAsync(
            skipCount: input.SkipCount,
            maxResultCount: input.MaxResultCount,
            filterText: input.FilterText,
            isSent: input.IsSent);

        return new PagedResultDto<EmailLogDto>(
            totalCount,
            ObjectMapper.Map<System.Collections.Generic.List<EmailLog>, System.Collections.Generic.List<EmailLogDto>>(items));
    }

    protected virtual async Task<string> RenderEmailBodyAsync(SendEmailDto input)
    {
        if (!input.IsBodyHtml)
        {
            return input.Body;
        }

        // Wrap the body in the standard ABP HTML layout template
        return await TemplateRenderer.RenderAsync(
            StandardEmailTemplates.Message,
            new { message = input.Body });
    }
}
