using Volo.Abp.Modularity;

namespace Acme.EmailSending;

[DependsOn(
    typeof(EmailSendingDomainModule),
    typeof(EmailSendingTestBaseModule)
)]
public class EmailSendingDomainTestModule : AbpModule
{

}
