using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Acme.EmailSending.Emails;

public interface IEmailLogRepository : IBasicRepository<EmailLog, Guid>
{
    Task<List<EmailLog>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? filterText = null,
        bool? isSent = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default);

    Task<long> GetCountAsync(
        string? filterText = null,
        bool? isSent = null,
        CancellationToken cancellationToken = default);
}
