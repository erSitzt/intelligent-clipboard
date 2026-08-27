using System.Text;

namespace IntelligentClipboard.Core;

/// <summary>
/// Parser für den Text, den Excel (und verwandte Programme) als CF_UNICODETEXT ablegen.
/// </summary>
/// <remarks>
/// Das Format ist bewusst kein simples Split: Excel setzt Zellen, die Tabulator, Zeilenumbruch
/// oder Anführungszeichen enthalten, in doppelte Anführungszeichen und verdoppelt innere <c>"</c>.
/// Ein Split auf <c>\t</c> bzw. <c>\r\n</c> zerreißt genau diese Zellen.
/// </remarks>
public static class TsvTableParser
{
    public static TableData Parse(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return TableData.Empty;

        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var i = 0;

        while (i < text.Length)
        {
            cell.Clear();

            if (text[i] == '"')
            {
                i++; // öffnendes Anführungszeichen
                while (i < text.Length)
                {
                    var c = text[i];
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i += 2;
                            continue;
                        }

                        i++; // schließendes Anführungszeichen
                        break;
                    }

                    cell.Append(c);
                    i++;
                }

                // Nachsichtig: alles zwischen schließendem Quote und Trennzeichen wörtlich übernehmen.
                while (i < text.Length && !IsSeparator(text[i]))
                {
                    cell.Append(text[i]);
                    i++;
                }
            }
            else
            {
                while (i < text.Length && !IsSeparator(text[i]))
                {
                    cell.Append(text[i]);
                    i++;
                }
            }

            row.Add(cell.ToString());

            if (i >= text.Length)
                break;

            if (text[i] == '\t')
            {
                i++;
                if (i >= text.Length)
                {
                    row.Add(string.Empty); // abschließender Tabulator => leere letzte Zelle
                    break;
                }

                continue;
            }

            // Zeilenende: \r\n, \n oder einzelnes \r
            if (text[i] == '\r')
            {
                i++;
                if (i < text.Length && text[i] == '\n') i++;
            }
            else
            {
                i++;
            }

            rows.Add(row.ToArray());
            row.Clear();

            // Ein abschließender Zeilenumbruch erzeugt keine Leerzeile.
            if (i >= text.Length)
                break;
        }

        if (row.Count > 0)
            rows.Add(row.ToArray());

        return new TableData(rows) { HadTrailingNewline = text[^1] is '\n' or '\r' };
    }

    private static bool IsSeparator(char c) => c is '\t' or '\r' or '\n';
}
