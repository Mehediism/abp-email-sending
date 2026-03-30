using System;
using System.Collections.Generic;
using System.Text;
using Acme.EmailSending.Localization;
using Volo.Abp.Application.Services;

namespace Acme.EmailSending;

/* Inherit your application services from this class.
 */
public abstract class EmailSendingAppService : ApplicationService
{
    protected EmailSendingAppService()
    {
        LocalizationResource = typeof(EmailSendingResource);
    }
}
