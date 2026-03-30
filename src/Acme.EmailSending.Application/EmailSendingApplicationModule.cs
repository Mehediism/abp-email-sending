using Volo.Abp.Account;
using Volo.Abp.Emailing;
using Volo.Abp.Mapperly;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;
using Volo.Abp.TextTemplating.Scriban;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.EmailSending;

[DependsOn(
    typeof(EmailSendingDomainModule),
    typeof(AbpAccountApplicationModule),
    typeof(EmailSendingApplicationContractsModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule),
    typeof(AbpEmailingModule),
    typeof(AbpTextTemplatingScribanModule)
    )]
public class EmailSendingApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddMapperlyObjectMapper<EmailSendingApplicationModule>();
    }
}
