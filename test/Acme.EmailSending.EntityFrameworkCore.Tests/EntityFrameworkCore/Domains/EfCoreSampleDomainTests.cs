using Acme.EmailSending.Samples;
using Xunit;

namespace Acme.EmailSending.EntityFrameworkCore.Domains;

[Collection(EmailSendingTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<EmailSendingEntityFrameworkCoreTestModule>
{

}
