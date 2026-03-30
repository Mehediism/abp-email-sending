using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Acme.EmailSending.Data;

/* This is used if database provider does't define
 * IEmailSendingDbSchemaMigrator implementation.
 */
public class NullEmailSendingDbSchemaMigrator : IEmailSendingDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
