using Acme.EmailSending.Emails;
using Microsoft.EntityFrameworkCore;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace Acme.EmailSending.EntityFrameworkCore;

public static class EmailSendingDbContextModelCreatingExtensions
{
    public static void ConfigureEmailSending(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<EmailLog>(b =>
        {
            b.ToTable(EmailSendingConsts.DbTablePrefix + "EmailLogs", EmailSendingConsts.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.To).IsRequired().HasMaxLength(256);
            b.Property(x => x.From).HasMaxLength(256);
            b.Property(x => x.Subject).IsRequired().HasMaxLength(512);
            b.Property(x => x.Body).IsRequired().HasMaxLength(65536);
            b.Property(x => x.ErrorMessage).HasMaxLength(2048);

            b.HasIndex(x => x.IsSent);
            b.HasIndex(x => x.CreationTime);
        });
    }
}
