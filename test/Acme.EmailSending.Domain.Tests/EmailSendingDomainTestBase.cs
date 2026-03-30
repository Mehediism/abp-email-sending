using Volo.Abp.Modularity;

namespace Acme.EmailSending;

/* Inherit from this class for your domain layer tests. */
public abstract class EmailSendingDomainTestBase<TStartupModule> : EmailSendingTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
