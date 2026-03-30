using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Acme.EmailSending.Emails;

public interface IEmailAppService : IApplicationService
{
    Task SendAsync(SendEmailDto input);

    Task<EmailLogDto> GetAsync(Guid id);

    Task<PagedResultDto<EmailLogDto>> GetListAsync(GetEmailLogListDto input);
}
