using Volo.Abp.Modularity;

namespace Acme.EmailSending;

public abstract class EmailSendingApplicationTestBase<TStartupModule> : EmailSendingTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
