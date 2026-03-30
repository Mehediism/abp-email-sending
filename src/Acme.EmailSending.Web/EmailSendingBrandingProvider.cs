using Microsoft.Extensions.Localization;
using Acme.EmailSending.Localization;
using Volo.Abp.Ui.Branding;
using Volo.Abp.DependencyInjection;

namespace Acme.EmailSending.Web;

[Dependency(ReplaceServices = true)]
public class EmailSendingBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<EmailSendingResource> _localizer;

    public EmailSendingBrandingProvider(IStringLocalizer<EmailSendingResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
