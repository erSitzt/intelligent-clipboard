using System.Text;

namespace IntelligentClipboard.Core.Formatting;

/// <summary>Zeichengetrennte Ausgabe – Pipe, Semikolon, Komma (CSV), Tabulator oder frei gewählt.</summary>
public sealed class DelimitedFormatter(FormatProfile profile) : ITableFormatter
{
    private readonly FormatProfile _profile = profile;

    public string Format(TableData data)
    {
        var delimiter = _profile.Delimiter;
        var rowSeparator = _profile.UseCrLf ? "\r\n" : "\n";

        var sb = new StringBuilder();

        // Eine einzelne Spalte wird zur Aufzählung in einer Zeile.
        if (_profile.JoinSingleColumn && data.ColumnCount <= 1 && data.RowCount > 1)
        {
            for (var r = 0; r < data.RowCount; r++)
            {
                var value = data.Cell(r, 0);
                if (value.Length == 0)
                    continue;

                if (sb.Length > 0) sb.Append(delimiter);
                sb.Append(FormatCell(value, delimiter, rowSeparator));
            }

            return sb.ToString();
        }

        for (var r = 0; r < data.RowCount; r++)
        {
            if (r > 0) sb.Append(rowSeparator);

            var row = data.Rows[r];
            for (var c = 0; c < row.Length; c++)
            {
                if (c > 0) sb.Append(delimiter);
                sb.Append(FormatCell(row[c], delimiter, rowSeparator));
            }
        }

        if (_profile.PreserveTrailingNewline && data.HadTrailingNewline)
            sb.Append(rowSeparator);

        return sb.ToString();
    }

    private string FormatCell(string cell, string delimiter, string rowSeparator)
    {
        cell = _profile.Newlines switch
        {
            NewlineMode.DurchLeerzeichen => CollapseNewlines(cell, " "),
            NewlineMode.AlsEscapeSequenz => CollapseNewlines(cell, "\\n"),
            _ => cell,
        };

        var collidesWithDelimiter = delimiter.Length > 0 && cell.Contains(delimiter, StringComparison.Ordinal);
        var hasNewline = cell.IndexOf('\n') >= 0 || cell.IndexOf('\r') >= 0;
        var hasQuote = cell.IndexOf('"') >= 0;

        switch (_profile.Quoting)
        {
            case QuoteMode.Immer:
                return Quote(cell);

            case QuoteMode.Nie:
                if (collidesWithDelimiter)
                    cell = cell.Replace(delimiter, " ", StringComparison.Ordinal);
                if (hasNewline)
                    cell = CollapseNewlines(cell, " ");
                return cell;

            default:
                // Ein Anführungszeichen mitten in der Zelle ist beim Wiedereinlesen eindeutig –
                // nur eines am Anfang wäre es nicht. Genau so hält es Excel auch.
                var needsQuote = collidesWithDelimiter
                                 || hasNewline
                                 || cell.StartsWith('"')
                                 || (_profile.QuoteCellsWithQuotes && hasQuote);
                return needsQuote ? Quote(cell) : cell;
        }
    }

    private static string Quote(string cell) =>
        string.Concat("\"", cell.Replace("\"", "\"\"", StringComparison.Ordinal), "\"");

    private static string CollapseNewlines(string cell, string replacement)
    {
        if (cell.IndexOf('\n') < 0 && cell.IndexOf('\r') < 0)
            return cell;

        return cell
            .Replace("\r\n", replacement, StringComparison.Ordinal)
            .Replace("\n", replacement, StringComparison.Ordinal)
            .Replace("\r", replacement, StringComparison.Ordinal);
    }
}
