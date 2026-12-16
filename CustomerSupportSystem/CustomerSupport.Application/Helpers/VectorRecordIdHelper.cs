using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CustomerSupport.Application.Helpers
{
  public static class VectorRecordIdHelper
  {
    // Generates a consistent GUID using the original SQL Server
    // table name and the primary key of the source record.
    // Unlike Guid.NewGuid(), this method generates the same GUID
    // whenever the same table name and source ID are provided.
    // This helps prevent duplicate Vector Records during reindexing.
    public static Guid GenerateId(string sourceTable, int sourceId)
    {
      // Ensure that the source table name is not null,
      // empty, or contains only whitespace characters.
      ArgumentException.ThrowIfNullOrWhiteSpace(sourceTable);

      // Ensure that the source record ID is greater than zero.
      ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceId);

      // Combine the table name and primary key to uniquely
      // identify the original SQL Server record.
      // Examples:
      // FAQs with ID 101                  => FAQS:101
      // KnowledgeBaseArticles with ID 101 => KNOWLEDGEBASEARTICLES:101

      // Even if two records have the same primary key,
      // their unique keys will differ if they belong to different tables.
      //
      // Trim() removes leading and trailing whitespace.
      // ToUpperInvariant() ensures consistent table name casing.
      // InvariantCulture ensures consistent ID-to-string conversion
      // regardless of the application's regional settings.
      string uniqueKey =
          $"{sourceTable.Trim().ToUpperInvariant()}:" +
          sourceId.ToString(CultureInfo.InvariantCulture);

      // Convert the unique key string into a byte array using
      // UTF-8 encoding because the SHA-256 hashing method
      // requires binary data as input.
      byte[] inputBytes = Encoding.UTF8.GetBytes(uniqueKey);

      // Generate a SHA-256 hash from the input byte array.
      // SHA-256 produces a fixed-length hash of 256 bits (32 bytes).
      // The same input always produces the same hash,
      // even after restarting the application.
      byte[] hashBytes = SHA256.HashData(inputBytes);

      // A GUID requires 128 bits (16 bytes), whereas
      // the generated SHA-256 hash contains 32 bytes.
      // AsSpan(0, 16) selects the first 16 bytes of the hash.
      // Use these bytes to construct and return a GUID.
      return new Guid(hashBytes.AsSpan(0, 16));
    }
  }
}
