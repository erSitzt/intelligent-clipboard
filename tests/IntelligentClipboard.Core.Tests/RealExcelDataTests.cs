using IntelligentClipboard.Core;
using IntelligentClipboard.Core.Formatting;
using Xunit;

namespace IntelligentClipboard.Core.Tests;

/// <summary>
/// Aufgezeichnet aus einer echten Excel-Instanz (Office 16, Gebietsschema de-DE) über
/// CF_UNICODETEXT. Vier Zeilen mit genau den Fällen, an denen naive Umwandlungen scheitern:
/// Dezimalkomma, Zeilenumbruch in der Zelle, Anführungszeichen mitten im Text und ein
/// Zellinhalt, der die Pipe selbst enthält.
/// </summary>
public class RealExcelDataTests
{
    private const string ExcelClipboard =
        "Artikel\tBezeichnung\tPreis\r\n" +
        "4711\tRohrzange\t12,9\r\n" +
        "815\t\"Winkel\nverzinkt\"\t4,5\r\n" +
        "1\tRohr 5\" a|b; c\t99\r\n";

    private static FormatProfile Profile(string id) =>
        FormatProfile.CreateDefaults().First(p => p.Id == id);

    [Fact]
    public void Wird_korrekt_zerlegt()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);

        Assert.Equal(4, table.RowCount);
        Assert.Equal(3, table.ColumnCount);
        Assert.False(table.IsRagged);
        Assert.True(table.HasMultilineCell);
        Assert.True(table.HadTrailingNewline);

        Assert.Equal("Winkel\nverzinkt", table.Rows[2][1]);
        Assert.Equal("Rohr 5\" a|b; c", table.Rows[3][1]);
        Assert.Equal("12,9", table.Rows[1][2]);
    }

    [Fact]
    public void Wird_von_Excel_erkannt()
    {
        string[] formats =
        [
            "EnhancedMetafile", "MetaFilePict", "Bitmap", "Biff12", "Biff8", "Biff5",
            "SymbolicLink", "DataInterchangeFormat", "XML Spreadsheet", "HTML Format",
            "UnicodeText", "Text", "Csv", "Rich Text Format", "Embed Source",
        ];

        Assert.Equal(ClipboardKind.Tabellenprogramm, TabularHeuristics.Classify(formats, ExcelClipboard));
    }

    [Fact]
    public void Original_Profil_stellt_den_Text_zeichengenau_wieder_her()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);

        Assert.Equal(ExcelClipboard, TableFormatter.Format(table, Profile("tab")));
    }

    [Fact]
    public void Pipe_Profil_liefert_das_erwartete_Ergebnis()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);

        Assert.Equal(
            "Artikel|Bezeichnung|Preis\r\n" +
            "4711|Rohrzange|12,9\r\n" +
            "815|Winkel verzinkt|4,5\r\n" +
            "1|\"Rohr 5\"\" a|b; c\"|99",
            TableFormatter.Format(table, Profile("pipe")));
    }

    [Fact]
    public void Csv_Profil_quotet_das_deutsche_Dezimalkomma()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);
        var result = TableFormatter.Format(table, Profile("csv"));

        Assert.Contains("4711,Rohrzange,\"12,9\"", result);
        Assert.Contains("\"Winkel\nverzinkt\"", result);
        Assert.Contains("\"Rohr 5\"\" a|b; c\"", result);
    }

    [Fact]
    public void Markdown_Profil_macht_aus_dem_Umbruch_ein_br()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);
        var result = TableFormatter.Format(table, Profile("markdown"));

        Assert.Contains("| Artikel", result);
        Assert.Contains("Winkel<br>verzinkt", result);
        Assert.Contains("Rohr 5\" a\\|b; c", result);
    }

    [Fact]
    public void Json_Profil_nutzt_die_Kopfzeile()
    {
        var table = TsvTableParser.Parse(ExcelClipboard);
        var result = TableFormatter.Format(table, Profile("json"));

        Assert.Contains("\"Artikel\": \"4711\"", result);
        Assert.Contains("\"Bezeichnung\": \"Rohrzange\"", result);
        Assert.Contains("\"Preis\": \"12,9\"", result);
    }
}
