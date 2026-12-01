using CustomerSupport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CustomerSupport.Infrastructure.Data.Configurations
{
  // Configures the AIUserMemories table using EF Core Fluent API.
  public sealed class AIUserMemoryConfiguration : IEntityTypeConfiguration<AIUserMemory>
  {
    public void Configure(EntityTypeBuilder<AIUserMemory> builder)
    {
      // Specify the database table name for user preferences.
      builder.ToTable("AIUserMemories");

      // Configure Id as the primary key.
      // Each saved memory has a unique identifier of type long.
      builder.HasKey(x => x.Id);

      // Configure the MemoryKey column.
      // Identifies the type of preference being stored.
      // Example: "preferred_language" or "response_style".
      // Required field with a maximum length of 80 characters.
      builder.Property(x => x.MemoryKey)
          .HasMaxLength(80)
          .IsRequired();

      // Configure the MemoryValue column.
      // Stores the actual preference selected by the user.
      // Example: "English" or "Use simple explanations".
      // Required field with a maximum length of 1000 characters.
      builder.Property(x => x.MemoryValue)
          .HasMaxLength(1000)
          .IsRequired();

      // Create a unique index on UserId and MemoryKey.
      // This prevents the same user from saving duplicate keys.
      //
      // Example:
      // User 1: preferred_language = English (Allowed)
      // User 2: preferred_language = Hindi   (Allowed)
      // User 1: preferred_language = Odia    (Duplicate key)
      //
      // To change an existing preference, update its MemoryValue.
      builder.HasIndex(x => new
      {
        x.UserId,
        x.MemoryKey
      })
      .IsUnique();

      // Configure the relationship between AIUserMemory and User.
      // One user can save multiple preferences.
      // Each saved preference belongs to one user.
      builder.HasOne(x => x.User)
          .WithMany()
          .HasForeignKey(x => x.UserId)

          // Prevent automatic deletion of saved preferences
          // when the associated user is deleted.
          // Related memories must be handled explicitly.
          .OnDelete(DeleteBehavior.Restrict);
    }
  }
}
