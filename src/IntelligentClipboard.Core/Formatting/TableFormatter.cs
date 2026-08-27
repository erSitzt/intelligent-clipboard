namespace IntelligentClipboard.Core.Formatting;

/// <summary>Einstiegspunkt: wählt anhand des Profils den passenden Formatter.</summary>
public static class TableFormatter
{
    public static string Format(TableData data, FormatProfile profile)
    {
        if (data.IsEmpty)
            return string.Empty;

        return Create(profile).Format(data);
    }

    public static ITableFormatter Create(FormatProfile profile) => profile.Kind switch
    {
        OutputKind.Markdown => new MarkdownTableFormatter(profile),
        OutputKind.SqlInList => new SqlInListFormatter(profile),
        OutputKind.Json => new JsonFormatter(profile),
        _ => new DelimitedFormatter(profile),
    };

    /// <summary>
    /// Entschlüsselt die üblichen Escape-Sequenzen aus dem Eingabefeld für eigene Trennzeichen,
    /// damit dort auch <c>\t</c> eingetippt werden kann.
    /// </summary>
    public static string UnescapeDelimiter(string? input)
    {
        if (string.IsNullOrEmpty(input) || input.IndexOf('\\') < 0)
            return input ?? string.Empty;

        var sb = new System.Text.StringBuilder(input.Length);
        for (var i = 0; i < input.Length; i++)
        {
            if (input[i] != '\\' || i + 1 >= input.Length)
            {
                sb.Append(input[i]);
                continue;
            }

            switch (input[++i])
            {
                case 't': sb.Append('\t'); break;
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case '0': sb.Append('\0'); break;
                case '\\': sb.Append('\\'); break;
                default: sb.Append('\\').Append(input[i]); break;
            }
        }

        return sb.ToString();
    }
}
