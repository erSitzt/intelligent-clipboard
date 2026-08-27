namespace IntelligentClipboard.Core;

public enum OutputKind
{
    Delimited,
    Markdown,
    SqlInList,
    Json,
}

public enum QuoteMode
{
    /// <summary>Nie quoten; kollidierende Zeichen werden durch Leerzeichen ersetzt.</summary>
    Nie,

    /// <summary>Nur quoten, wenn die Zelle Trennzeichen, Anführungszeichen oder Umbrüche enthält.</summary>
    NurWennNoetig,

    Immer,
}

public enum NewlineMode
{
    /// <summary>Umbruch in der Zelle behalten und die Zelle quoten.</summary>
    Quoten,

    DurchLeerzeichen,

    /// <summary>Umbruch als zweistellige Escape-Sequenz \n schreiben.</summary>
    AlsEscapeSequenz,
}

/// <summary>Ein auswählbares Zielformat. Wird als JSON in den Einstellungen abgelegt.</summary>
public sealed class FormatProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Label { get; set; } = string.Empty;

    public OutputKind Kind { get; set; } = OutputKind.Delimited;

    /// <summary>Trennzeichen für <see cref="OutputKind.Delimited"/>, bereits entschlüsselt (kein \t mehr).</summary>
    public string Delimiter { get; set; } = "|";

    public QuoteMode Quoting { get; set; } = QuoteMode.NurWennNoetig;

    public NewlineMode Newlines { get; set; } = NewlineMode.Quoten;

    public bool UseCrLf { get; set; } = true;

    /// <summary>Rein numerische Werte in der SQL-Liste ebenfalls quoten.</summary>
    public bool SqlQuoteNumbers { get; set; }

    /// <summary>Erste Zeile als Schlüssel/Kopfzeile verwenden (JSON, Markdown).</summary>
    public bool UseHeaderRow { get; set; } = true;

    /// <summary>Markdown-Spalten auf gleiche Breite auffüllen.</summary>
    public bool PadColumns { get; set; } = true;

    /// <summary>
    /// Eine einzelne kopierte Spalte zu einer Zeile zusammenfassen. Genau dafür wird eine
    /// Spalte meist kopiert – als fertige Aufzählung. Für Tabulator und CSV bleibt es aus,
    /// dort ist die Zeilenstruktur die Aussage.
    /// </summary>
    public bool JoinSingleColumn { get; set; }

    /// <summary>
    /// Auch quoten, wenn die Zelle nur irgendwo ein Anführungszeichen enthält. Excel selbst tut
    /// das nicht – <c>Rohr 5" lang</c> bleibt dort unverändert stehen. Für CSV nach RFC 4180
    /// ist es dagegen die saubere Schreibweise.
    /// </summary>
    public bool QuoteCellsWithQuotes { get; set; }

    /// <summary>Abschließenden Zeilenumbruch des Originals wieder anhängen.</summary>
    public bool PreserveTrailingNewline { get; set; }

    public FormatProfile Clone() => (FormatProfile)MemberwiseClone();

    public static IReadOnlyList<FormatProfile> CreateDefaults() =>
    [
        new() { Id = "tab",      Label = "Tabulator (Original)", Kind = OutputKind.Delimited, Delimiter = "\t", Quoting = QuoteMode.NurWennNoetig, PreserveTrailingNewline = true },
        new() { Id = "pipe",     Label = "Pipe  |",              Kind = OutputKind.Delimited, Delimiter = "|",  Quoting = QuoteMode.NurWennNoetig, Newlines = NewlineMode.DurchLeerzeichen, JoinSingleColumn = true },
        new() { Id = "semi",     Label = "Semikolon  ;",         Kind = OutputKind.Delimited, Delimiter = ";",  Quoting = QuoteMode.NurWennNoetig, JoinSingleColumn = true },
        new() { Id = "csv",      Label = "Komma (CSV, RFC 4180)", Kind = OutputKind.Delimited, Delimiter = ",", Quoting = QuoteMode.NurWennNoetig, QuoteCellsWithQuotes = true },
        new() { Id = "markdown", Label = "Markdown-Tabelle",     Kind = OutputKind.Markdown },
        new() { Id = "sql",      Label = "SQL IN-Liste",         Kind = OutputKind.SqlInList },
        new() { Id = "json",     Label = "JSON",                 Kind = OutputKind.Json },
    ];
}
