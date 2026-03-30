using Acme.EmailSending.Samples;
using Xunit;

namespace Acme.EmailSending.EntityFrameworkCore.Applications;

[Collection(EmailSendingTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<EmailSendingEntityFrameworkCoreTestModule>
{

}
