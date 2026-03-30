using Volo.Abp.Modularity;

namespace Acme.EmailSending;

[DependsOn(
    typeof(EmailSendingApplicationModule),
    typeof(EmailSendingDomainTestModule)
)]
public class EmailSendingApplicationTestModule : AbpModule
{

}
