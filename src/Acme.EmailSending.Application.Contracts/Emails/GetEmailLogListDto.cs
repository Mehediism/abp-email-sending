using Volo.Abp.Application.Dtos;

namespace Acme.EmailSending.Emails;

public class GetEmailLogListDto : PagedAndSortedResultRequestDto
{
    public string? FilterText { get; set; }
    public bool? IsSent { get; set; }

    public GetEmailLogListDto()
    {
        MaxResultCount = 20;
    }
}
