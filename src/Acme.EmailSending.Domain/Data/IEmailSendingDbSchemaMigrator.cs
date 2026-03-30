using System.Threading.Tasks;

namespace Acme.EmailSending.Data;

public interface IEmailSendingDbSchemaMigrator
{
    Task MigrateAsync();
}
