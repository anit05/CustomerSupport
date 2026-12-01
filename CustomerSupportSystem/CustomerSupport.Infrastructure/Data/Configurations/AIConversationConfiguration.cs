using CustomerSupport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupport.Infrastructure.Data.Configurations
{
  // Configures the AIConversations table using EF Core Fluent API.
  public sealed class AIConversationConfiguration : IEntityTypeConfiguration<AIConversation>
  {
    public void Configure(EntityTypeBuilder<AIConversation> builder)
    {
      // Specify the database table name for AIConversation.
      builder.ToTable("AIConversations");

      // Configure Id as the primary key.
      // Each conversation has a unique identifier (Guid).
      builder.HasKey(x => x.Id);

      // Configure the Title column.
      // A title is required and cannot exceed 150 characters.
      builder.Property(x => x.Title)
          .HasMaxLength(150)
          .IsRequired();

      // Set the default sequence number to 1.
      // The first message in a new conversation starts at 1.
      builder.Property(x => x.NextSequenceNumber)
          .HasDefaultValue(1);

      // Configure RowVersion for optimistic concurrency control.
      // SQL Server automatically updates this value when a row changes.
      // EF Core uses it to detect conflicting updates.
      builder.Property(x => x.RowVersion)
          .IsRowVersion();

      // Create an index on UserId and LastActivityAtUtc.
      // Helps efficiently retrieve and sort conversations
      // belonging to a particular user by their last activity.
      builder.HasIndex(x => new
      {
        x.UserId,
        x.LastActivityAtUtc
      });

      // Configure the relationship between AIConversation and User.
      // One user can have multiple conversations.
      // Each conversation belongs to one user.
      builder.HasOne(x => x.User)
          .WithMany()
          .HasForeignKey(x => x.UserId)

          // Prevent SQL Server from automatically deleting
          // conversations when their associated user is deleted.
          // The application must handle related records explicitly.
          .OnDelete(DeleteBehavior.Restrict);
    }
  }
}

