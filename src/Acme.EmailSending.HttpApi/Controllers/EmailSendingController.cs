using Acme.EmailSending.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Acme.EmailSending.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class EmailSendingController : AbpControllerBase
{
    protected EmailSendingController()
    {
        LocalizationResource = typeof(EmailSendingResource);
    }
}
