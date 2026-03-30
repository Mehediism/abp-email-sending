using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Acme.EmailSending.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Acme.EmailSending.Emails;

public class EfCoreEmailLogRepository :
    EfCoreRepository<EmailSendingDbContext, EmailLog, Guid>,
    IEmailLogRepository
{
    public EfCoreEmailLogRepository(IDbContextProvider<EmailSendingDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<EmailLog>> GetListAsync(
        int skipCount,
        int maxResultCount,
        string? filterText = null,
        bool? isSent = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .WhereIf(!filterText.IsNullOrWhiteSpace(),
                x => x.To.Contains(filterText!) || x.Subject.Contains(filterText!))
            .WhereIf(isSent.HasValue, x => x.IsSent == isSent!.Value)
            .OrderByDescending(x => x.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? filterText = null,
        bool? isSent = null,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .WhereIf(!filterText.IsNullOrWhiteSpace(),
                x => x.To.Contains(filterText!) || x.Subject.Contains(filterText!))
            .WhereIf(isSent.HasValue, x => x.IsSent == isSent!.Value)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }
}
