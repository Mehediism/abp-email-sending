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
    {
        return _emailAppService.SendAsync(input);
    }

    [HttpGet("{id}")]
    public virtual Task<EmailLogDto> GetAsync(Guid id)
    {
        return _emailAppService.GetAsync(id);
    }

    [HttpGet]
    public virtual Task<PagedResultDto<EmailLogDto>> GetListAsync(GetEmailLogListDto input)
    {
        return _emailAppService.GetListAsync(input);
    }
}
