using Acme.EmailSending.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace Acme.EmailSending.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(EmailSendingEntityFrameworkCoreModule),
    typeof(EmailSendingApplicationContractsModule)
    )]
public class EmailSendingDbMigratorModule : AbpModule
{
}
