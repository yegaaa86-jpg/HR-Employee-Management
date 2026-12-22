using System.Text;

namespace EmployeeAccounting.DAL;

/// <summary>
/// Читает одноколоночные UTF-8 CSV-файлы справочников из папки SeedData.
/// </summary>
public static class CsvSeedReader
{
    public static async Task<IReadOnlyList<string>> ReadNamesAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"Не найден CSV-файл справочных данных: \"{filePath}\".",
                filePath);
        }

        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(filePath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        bool isFirstNonEmptyLine = true;
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } rawLine)
        {
            var value = UnquoteCsvField(rawLine.Trim());
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (isFirstNonEmptyLine)
            {
                isFirstNonEmptyLine = false;
                if (value.Equals("name", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
            }

            if (seen.Add(value))
            {
                result.Add(value);
            }
        }

        return result;
    }

    private static string UnquoteCsvField(string line)
    {
        if (line.Length >= 2 && line[0] == '"' && line[^1] == '"')
        {
            return line[1..^1].Replace("\"\"", "\"").Trim();
        }

        return line;
    }
}
