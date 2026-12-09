using CustomerSupport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CustomerSupport.Infrastructure.Data.Configurations
{
  public sealed class AIReportJobConfiguration : IEntityTypeConfiguration<AIReportJob>
  {
    public void Configure(EntityTypeBuilder<AIReportJob> builder)
    {
      builder.ToTable("AIReportJobs");
      builder.HasKey(x => x.Id);

      // Store provider and model identifiers.
      builder.Property(x => x.Provider).HasMaxLength(100);
      builder.Property(x => x.Model).HasMaxLength(500);

      // Store the exact application prompts and generated report.
      builder.Property(x => x.SystemPrompt).HasColumnType("nvarchar(max)");
      builder.Property(x => x.UserPrompt).HasColumnType("nvarchar(max)");
      builder.Property(x => x.Result).HasColumnType("nvarchar(max)");
      builder.Property(x => x.ErrorMessage).HasMaxLength(500);

      builder.HasIndex(x => new { x.Status, x.CreatedAt });
      builder.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
  }
}
