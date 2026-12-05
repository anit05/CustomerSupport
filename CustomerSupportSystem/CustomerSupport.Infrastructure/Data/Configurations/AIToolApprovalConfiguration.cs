
using CustomerSupport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CustomerSupport.Infrastructure.Data.Configurations
{
    public sealed class AIToolApprovalConfiguration : IEntityTypeConfiguration<AIToolApproval>
    {
        public void Configure(EntityTypeBuilder<AIToolApproval> builder)
        {
            builder.ToTable("AIToolApprovals");
            builder.HasKey(x => x.Id);

            // Store readable snapshot values for the approval screen.
            builder.Property(x => x.ProductName).HasMaxLength(200);
            builder.Property(x => x.CategoryName).HasMaxLength(150);
            builder.Property(x => x.CurrentPriority).HasMaxLength(50);
            builder.Property(x => x.CurrentAssignee).HasMaxLength(500);
            builder.Property(x => x.SupportExecutiveName).HasMaxLength(500);
            builder.Property(x => x.CurrentStatus).HasMaxLength(50);
            builder.Property(x => x.ProposedStatus).HasMaxLength(50);

            // Limit the lengths of optional text fields.
            builder.Property(x => x.Subject).HasMaxLength(200);
            builder.Property(x => x.Description).HasMaxLength(5000);
            builder.Property(x => x.Reason).HasMaxLength(500);
            builder.Property(x => x.ExpectedTicketVersion).HasMaxLength(8);
            builder.Property(x => x.ResultTicketNumber).HasMaxLength(100);
            builder.Property(x => x.ResultStatus).HasMaxLength(50);
            builder.Property(x => x.ResultPriority).HasMaxLength(50);

            // SQL Server generates the approval concurrency token.
            builder.Property(x => x.RowVersion).IsRowVersion();

            // Retrieve the latest requests for one user efficiently.
            builder.HasIndex(x => new { x.UserId, x.CreatedAt });
        }
    }
}