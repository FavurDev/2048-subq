using System.Text;
using Xunit.Sdk;

namespace The2048.Core.Tests.TestHelpers;

/// <summary>
/// Provides deep equality assertions for two-dimensional integer grids with a readable
/// diff (expected grid, actual grid and every differing coordinate) on failure.
/// </summary>
public static class GridAssert
{
    /// <summary>
    /// Asserts that two grids have identical dimensions and cell values.
    /// </summary>
    /// <param name="expected">The expected grid.</param>
    /// <param name="actual">The actual grid.</param>
    /// <param name="context">Optional context prefix included in the failure message.</param>
    /// <exception cref="XunitException">
    /// Thrown when exactly one grid is null, the dimensions differ, or any cell differs.
    /// </exception>
    public static void AreEqual(int[,] expected, int[,] actual, string? context = null)
    {
        string prefix = string.IsNullOrEmpty(context) ? string.Empty : context + ": ";

        if (ReferenceEquals(expected, actual))
        {
            return;
        }

        if (expected is null && actual is null)
        {
            return;
        }

        if (expected is null)
        {
            throw new XunitException(prefix + "expected grid is null but actual grid is not null");
        }

        if (actual is null)
        {
            throw new XunitException(prefix + "actual grid is null but expected grid is not null");
        }

        int expectedRows = expected.GetLength(0);
        int expectedCols = expected.GetLength(1);
        int actualRows = actual.GetLength(0);
        int actualCols = actual.GetLength(1);

        if (expectedRows != actualRows || expectedCols != actualCols)
        {
            throw new XunitException(
                prefix + "grid dimension mismatch: expected " + expectedRows + "x" + expectedCols +
                ", actual " + actualRows + "x" + actualCols + Environment.NewLine +
                "Expected:" + Environment.NewLine + Render(expected) +
                "Actual:" + Environment.NewLine + Render(actual));
        }

        var mismatches = new List<(int Row, int Col, int Expected, int Actual)>();
        for (int row = 0; row < expectedRows; row++)
        {
            for (int col = 0; col < expectedCols; col++)
            {
                if (expected[row, col] != actual[row, col])
                {
                    mismatches.Add((row, col, expected[row, col], actual[row, col]));
                }
            }
        }

        if (mismatches.Count == 0)
        {
            return;
        }

        var message = new StringBuilder();
        message.Append(prefix)
            .Append("grid mismatch (")
            .Append(mismatches.Count)
            .Append(" differing cell(s))")
            .Append(Environment.NewLine)
            .Append("Expected (")
            .Append(expectedRows)
            .Append('x')
            .Append(expectedCols)
            .Append("):")
            .Append(Environment.NewLine)
            .Append(Render(expected))
            .Append("Actual (")
            .Append(actualRows)
            .Append('x')
            .Append(actualCols)
            .Append("):")
            .Append(Environment.NewLine)
            .Append(Render(actual))
            .Append("Mismatches:")
            .Append(Environment.NewLine);

        foreach (var mismatch in mismatches)
        {
            message.Append("  (")
                .Append(mismatch.Row)
                .Append(", ")
                .Append(mismatch.Col)
                .Append("): expected ")
                .Append(mismatch.Expected)
                .Append(", actual ")
                .Append(mismatch.Actual)
                .Append(Environment.NewLine);
        }

        throw new XunitException(message.ToString());
    }

    private static string Render(int[,] grid)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);
        var builder = new StringBuilder();

        for (int row = 0; row < rows; row++)
        {
            builder.Append("  ");
            for (int col = 0; col < cols; col++)
            {
                if (col > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(grid[row, col]);
            }

            builder.Append(Environment.NewLine);
        }

        return builder.ToString();
    }
}
