using System.Globalization;
using System.Text;

namespace IntelligentClipboard.Core.Formatting;

/// <summary>
/// Eine Spalte wird zu <c>'a', 'b', 'c'</c> für eine IN-Klausel, mehrere Spalten zu einer
/// Tupel-Liste <c>('a','b'), ('c','d')</c> für VALUES.
/// </summary>
public sealed class SqlInListFormatter(FormatProfile profile) : ITableFormatter
{
    private readonly FormatProfile _profile = profile;

    public string Format(TableData data)
    {
        var newline = _profile.UseCrLf ? "\r\n" : "\n";

        if (data.ColumnCount <= 1)
        {
            var values = new List<string>(data.RowCount);
            for (var r = 0; r < data.RowCount; r++)
            {
                var cell = data.Cell(r, 0);
                if (cell.Length == 0 && data.RowCount > 1)
                    continue; // Leerzeilen aus einer Spaltenauswahl sind nie gemeint.
                values.Add(Literal(cell));
            }

            return string.Join(", ", values);
        }

        var sb = new StringBuilder();
        for (var r = 0; r < data.RowCount; r++)
        {
            if (r > 0) sb.Append(',').Append(newline);

            sb.Append('(');
            for (var c = 0; c < data.ColumnCount; c++)
            {
                if (c > 0) sb.Append(", ");
                sb.Append(Literal(data.Cell(r, c)));
            }

            sb.Append(')');
        }

        return sb.ToString();
    }

    private string Literal(string cell)
    {
        if (!_profile.SqlQuoteNumbers && IsSqlNumber(cell))
            return cell;

        return string.Concat("'", cell.Replace("'", "''", StringComparison.Ordinal), "'");
    }

    /// <summary>
    /// Nur Zahlen in SQL-Schreibweise bleiben ohne Anführungszeichen. Zwei Fälle sind bewusst
    /// ausgenommen: ein deutsches <c>12,90</c> wäre unquotiert in SQL zwei Werte, und eine
    /// Artikelnummer wie <c>0815</c> würde ihre führende Null verlieren. Beides fängt der
    /// Rückweg-Vergleich ab – nur was exakt so wieder herauskommt, gilt als Zahl.
    /// </summary>
    private static bool IsSqlNumber(string cell)
    {
        if (cell.Length == 0)
            return false;

        return decimal.TryParse(cell, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                   CultureInfo.InvariantCulture, out var value)
               && string.Equals(value.ToString(CultureInfo.InvariantCulture), cell, StringComparison.Ordinal);
    }
}
