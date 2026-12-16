using CustomerSupport.Application.Exceptions;
namespace CustomerSupport.Application.Helpers
{
  public static class VectorSimilarityHelper
  {
    // Compares two Embedding vectors using Cosine Similarity.
    // Returns a similarity score between -1 and +1.
    public static double CosineSimilarity(float[] firstVector, float[] secondVector)
    {
      // Both vectors must contain numerical values.
      // They must also have the same number of dimensions
      // because we compare values at corresponding positions.
      if (firstVector == null || secondVector == null ||
          firstVector.Length == 0 || firstVector.Length != secondVector.Length)
      {
        throw new AIException("Invalid vector dimensions.");
      }

      // Step 1: Calculate the Dot Product of both vectors.
      // Multiply the corresponding values of both vectors
      // and add all the multiplication results together.
      double dotProduct = CalculateDotProduct(firstVector, secondVector);

      // Step 2: Calculate the Magnitude (mathematical length) of the first vector.
      double firstVectorMagnitude = CalculateMagnitude(firstVector);

      // Step 3: Calculate the Magnitude (mathematical length) of the second vector.
      double secondVectorMagnitude = CalculateMagnitude(secondVector);

      // If either vector contains only zeros, its Magnitude will be zero.
      // A zero vector does not have a defined direction.
      // Also, dividing zero by zero produces NaN.
      // Therefore, Cosine Similarity cannot be calculated.
      if (firstVectorMagnitude == 0 || secondVectorMagnitude == 0)
      {
        throw new AIException("Zero vector is not supported.");
      }

      // Step 4: Calculate the final Cosine Similarity score.
      // Formula:
      // Cosine Similarity = Dot Product /
      // (Magnitude of First Vector * Magnitude of Second Vector)
      double score = dotProduct / (firstVectorMagnitude * secondVectorMagnitude);

      // Mathematically, Cosine Similarity must be between -1 and +1.
      // However, floating-point rounding errors may produce
      // values slightly outside this range.
      // Math.Clamp ensures that the final score remains between -1 and +1.
      return Math.Clamp(score, -1.0, 1.0);
    }

    // Calculates the Dot Product of two vectors.
    // For example:
    // First Vector:  [1, 2, 3]
    // Second Vector: [2, 3, 4]
    // Dot Product = (1 * 2) + (2 * 3) + (3 * 4)
    //             = 2 + 6 + 12
    //             = 20
    private static double CalculateDotProduct(float[] firstVector, float[] secondVector)
    {
      // Stores the running total of the multiplication results from both vectors.
      double dotProduct = 0;

      // Visit each numerical value in both vectors.
      for (int i = 0; i < firstVector.Length; i++)
      {
        // Retrieve the values at the same position from both vectors.
        // Use double for greater numerical precision during mathematical calculations.
        double firstValue = firstVector[i];
        double secondValue = secondVector[i];

        // Multiply the corresponding values
        // and add the result to the running total.
        dotProduct = dotProduct + (firstValue * secondValue);
      }

      // Return the final Dot Product.
      return dotProduct;
    }

    // Calculates the Magnitude (mathematical length) of a given vector.
    // For example:
    // Vector: [1, 2, 3]
    // Magnitude = Square Root of (1² + 2² + 3²)
    //           = Square Root of (1 + 4 + 9)
    //           = Square Root of 14
    //           = 3.7417 (approximately)
    private static double CalculateMagnitude(float[] vector)
    {
      // Stores the sum of squared numerical values present in the vector.
      double sumOfSquares = 0;

      // Visit every numerical value in the vector.
      for (int i = 0; i < vector.Length; i++)
      {
        // Retrieve the current numerical value.
        // Use double for greater numerical precision.
        double value = vector[i];

        // Multiply the value by itself to calculate
        // its square and add it to the running total.
        sumOfSquares += value * value;
      }

      // Calculate the square root of the sum of squares.
      // This represents the mathematical length of the vector.
      double magnitude = Math.Sqrt(sumOfSquares);

      // Return the calculated Magnitude.
      return magnitude;
    }
  }
}
