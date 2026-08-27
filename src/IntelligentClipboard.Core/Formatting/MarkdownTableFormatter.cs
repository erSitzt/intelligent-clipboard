using System.Text;

namespace IntelligentClipboard.Core.Formatting;

/// <summary>Markdown-Tabelle mit der ersten Zeile als Kopf.</summary>
public sealed class MarkdownTableFormatter(FormatProfile profile) : ITableFormatter
{
    private readonly FormatProfile _profile = profile;

    public string Format(TableData data)
    {
        var columns = Math.Max(data.ColumnCount, 1);
        var cells = new List<string[]>(data.RowCount);
        for (var r = 0; r < data.RowCount; r++)
        {
            var row = new string[columns];
            for (var c = 0; c < columns; c++)
                row[c] = Escape(data.Cell(r, c));
            cells.Add(row);
        }

        var widths = new int[columns];
        if (_profile.PadColumns)
        {
            for (var c = 0; c < columns; c++)
            {
                var width = 3; // Mindestbreite für die Trennzeile ---
                foreach (var row in cells)
                    if (row[c].Length > width) width = row[c].Length;
                widths[c] = width;
            }
        }

        var sb = new StringBuilder();
        var hasHeader = _profile.UseHeaderRow && cells.Count > 0;
        var bodyStart = hasHeader ? 1 : 0;

        if (hasHeader)
        {
            AppendRow(sb, cells[0], widths);
            AppendSeparator(sb, columns, widths);
        }
        else
        {
            // Ohne Kopfzeile braucht Markdown trotzdem eine – dann eben leer.
            AppendRow(sb, new string[columns], widths);
            AppendSeparator(sb, columns, widths);
        }

        for (var r = bodyStart; r < cells.Count; r++)
            AppendRow(sb, cells[r], widths);

        return sb.ToString().TrimEnd('\r', '\n');
    }

    private void AppendRow(StringBuilder sb, string[] row, int[] widths)
    {
        sb.Append('|');
        for (var c = 0; c < row.Length; c++)
        {
            sb.Append(' ');
            sb.Append(_profile.PadColumns ? (row[c] ?? string.Empty).PadRight(widths[c]) : row[c] ?? string.Empty);
            sb.Append(" |");
        }

        sb.Append(_profile.UseCrLf ? "\r\n" : "\n");
    }

    private void AppendSeparator(StringBuilder sb, int columns, int[] widths)
    {
        sb.Append('|');
        for (var c = 0; c < columns; c++)
        {
            sb.Append(' ');
            sb.Append(new string('-', _profile.PadColumns ? widths[c] : 3));
            sb.Append(" |");
        }

        sb.Append(_profile.UseCrLf ? "\r\n" : "\n");
    }

    private static string Escape(string cell) => cell
        .Replace("|", "\\|", StringComparison.Ordinal)
        .Replace("\r\n", "<br>", StringComparison.Ordinal)
        .Replace("\n", "<br>", StringComparison.Ordinal)
        .Replace("\r", "<br>", StringComparison.Ordinal);
}
