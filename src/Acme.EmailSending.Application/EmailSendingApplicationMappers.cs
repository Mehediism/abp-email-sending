using Acme.EmailSending.Emails;
using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Acme.EmailSending;

[Mapper]
public partial class EmailSendingApplicationMappers
{
    [MapperIgnoreSource(nameof(EmailLog.ExtraProperties))]
    [MapperIgnoreSource(nameof(EmailLog.ConcurrencyStamp))]
    public partial EmailLogDto EmailLogToDto(EmailLog emailLog);
}
