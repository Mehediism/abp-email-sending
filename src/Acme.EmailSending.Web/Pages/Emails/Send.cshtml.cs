using System.Threading.Tasks;
using Acme.EmailSending.Emails;
using Microsoft.AspNetCore.Mvc;

namespace Acme.EmailSending.Web.Pages.Emails;

public class SendModel : EmailSendingPageModel
{
    [BindProperty]
    public SendEmailDto Input { get; set; } = new();

    public bool? IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }

    private readonly IEmailAppService _emailAppService;

    public SendModel(IEmailAppService emailAppService)
    {
        _emailAppService = emailAppService;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostSendAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _emailAppService.SendAsync(Input);
            IsSuccess = true;
            Input = new SendEmailDto();
        }
        catch (System.Exception ex)
        {
            IsSuccess = false;
            ErrorMessage = ex.Message;
        }

        return Page();
    }
}
