using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Acme.EmailSending.Data;
using Volo.Abp.DependencyInjection;

namespace Acme.EmailSending.EntityFrameworkCore;

public class EntityFrameworkCoreEmailSendingDbSchemaMigrator
    : IEmailSendingDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreEmailSendingDbSchemaMigrator(
        IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolve the EmailSendingDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<EmailSendingDbContext>()
            .Database
            .MigrateAsync();
    }
}
