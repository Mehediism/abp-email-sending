using System.Threading.Tasks;
using Acme.EmailSending.Emails;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;

namespace Acme.EmailSending.Web.Pages.Emails;

public class LogsModel : EmailSendingPageModel
{
    [BindProperty(SupportsGet = true)]
    public string? FilterText { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsSent { get; set; }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public PagedResultDto<EmailLogDto> EmailLogs { get; set; } = new(0, []);

    private readonly IEmailAppService _emailAppService;

    public LogsModel(IEmailAppService emailAppService)
    {
        _emailAppService = emailAppService;
    }

    public async Task OnGetAsync()
    {
        EmailLogs = await _emailAppService.GetListAsync(new GetEmailLogListDto
        {
            FilterText = FilterText,
            IsSent = IsSent,
            SkipCount = (CurrentPage - 1) * 20,
            MaxResultCount = 20
        });
    }
}
