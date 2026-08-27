using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace IntelligentClipboard.Core.Formatting;

/// <summary>
/// Mit Kopfzeile ein Array von Objekten, ohne Kopfzeile ein Array von Arrays.
/// Umlaute bleiben lesbar, sie werden nicht als \uXXXX maskiert.
/// </summary>
public sealed class JsonFormatter(FormatProfile profile) : ITableFormatter
{
    private readonly FormatProfile _profile = profile;

    public string Format(TableData data)
    {
        var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions
        {
            Indented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }))
        {
            writer.WriteStartArray();

            var useHeader = _profile.UseHeaderRow && data.RowCount > 1 && data.ColumnCount > 1;
            if (useHeader)
            {
                var keys = BuildKeys(data);
                for (var r = 1; r < data.RowCount; r++)
                {
                    writer.WriteStartObject();
                    for (var c = 0; c < data.ColumnCount; c++)
                        writer.WriteString(keys[c], data.Cell(r, c));
                    writer.WriteEndObject();
                }
            }
            else if (data.ColumnCount <= 1)
            {
                for (var r = 0; r < data.RowCount; r++)
                    writer.WriteStringValue(data.Cell(r, 0));
            }
            else
            {
                for (var r = 0; r < data.RowCount; r++)
                {
                    writer.WriteStartArray();
                    for (var c = 0; c < data.ColumnCount; c++)
                        writer.WriteStringValue(data.Cell(r, c));
                    writer.WriteEndArray();
                }
            }

            writer.WriteEndArray();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Leere Kopfzellen werden zu spalte_N, Dubletten bekommen _2, _3, … angehängt.</summary>
    private static string[] BuildKeys(TableData data)
    {
        var keys = new string[data.ColumnCount];
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var c = 0; c < data.ColumnCount; c++)
        {
            var key = data.Cell(0, c).Trim();
            if (key.Length == 0)
                key = $"spalte_{c + 1}";

            if (seen.TryGetValue(key, out var count))
            {
                seen[key] = ++count;
                key = $"{key}_{count}";
            }
            else
            {
                seen[key] = 1;
            }

            keys[c] = key;
        }

        return keys;
    }
}
