using Xunit;

namespace Acme.EmailSending.EntityFrameworkCore;

[CollectionDefinition(EmailSendingTestConsts.CollectionDefinitionName)]
public class EmailSendingEntityFrameworkCoreCollection : ICollectionFixture<EmailSendingEntityFrameworkCoreFixture>
{

}
