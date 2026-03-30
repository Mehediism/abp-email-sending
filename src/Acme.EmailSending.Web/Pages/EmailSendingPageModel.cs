using Acme.EmailSending.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Acme.EmailSending.Web.Pages;

/* Inherit your PageModel classes from this class.
 */
public abstract class EmailSendingPageModel : AbpPageModel
{
    protected EmailSendingPageModel()
    {
        LocalizationResourceType = typeof(EmailSendingResource);
    }
}
