using IntelligentClipboard.Core;
using IntelligentClipboard.Core.Formatting;
using Xunit;

namespace IntelligentClipboard.Core.Tests;

public class FormatterTests
{
    private static TableData Parse(string text) => TsvTableParser.Parse(text);

    private static FormatProfile Pipe(QuoteMode quoting = QuoteMode.NurWennNoetig,
        NewlineMode newlines = NewlineMode.Quoten) =>
        new() { Kind = OutputKind.Delimited, Delimiter = "|", Quoting = quoting, Newlines = newlines };

    [Fact]
    public void Pipe_ersetzt_Tabulatoren()
    {
        var result = TableFormatter.Format(Parse("Artikel\tMenge\r\n4711\t3\r\n"), Pipe());

        Assert.Equal("Artikel|Menge\r\n4711|3", result);
    }

    [Fact]
    public void Kollision_wird_nur_bei_Bedarf_gequotet()
    {
        var result = TableFormatter.Format(Parse("\"a|b\"\tc\r\nx\ty\r\n"), Pipe());

        Assert.Equal("\"a|b\"|c\r\nx|y", result);
    }

    [Fact]
    public void QuoteMode_Immer_quotet_jede_Zelle()
    {
        var result = TableFormatter.Format(Parse("a\tb\r\n"), Pipe(QuoteMode.Immer));

        Assert.Equal("\"a\"|\"b\"", result);
    }

    [Fact]
    public void QuoteMode_Nie_ersetzt_das_Trennzeichen_durch_ein_Leerzeichen()
    {
        var result = TableFormatter.Format(Parse("\"a|b\"\tc\r\n"), Pipe(QuoteMode.Nie));

        Assert.Equal("a b|c", result);
    }

    [Fact]
    public void Anfuehrungszeichen_mitten_in_der_Zelle_bleiben_unangetastet()
    {
        // Genauso hält es Excel: 5" Rohr wird nicht gequotet, weil es beim Wiedereinlesen
        // eindeutig bleibt.
        var result = TableFormatter.Format(Parse("\"sagt \"\"hallo\"\"\"\tb\r\n"), Pipe());

        Assert.Equal("sagt \"hallo\"|b", result);
    }

    [Fact]
    public void Csv_quotet_Anfuehrungszeichen_nach_RFC_4180()
    {
        var profile = new FormatProfile { Delimiter = ",", Quoting = QuoteMode.NurWennNoetig, QuoteCellsWithQuotes = true };
        var result = TableFormatter.Format(Parse("\"sagt \"\"hallo\"\"\"\tb\r\n"), profile);

        Assert.Equal("\"sagt \"\"hallo\"\"\",b", result);
    }

    [Fact]
    public void Fuehrendes_Anfuehrungszeichen_muss_gequotet_werden()
    {
        // "abc" als Zellinhalt würde sonst beim Wiedereinlesen zu abc.
        var table = new TableData([["\"abc\"", "b"]]);
        var result = TableFormatter.Format(table, Pipe());

        Assert.Equal("\"\"\"abc\"\"\"|b", result);
        Assert.Equal("\"abc\"", TsvTableParser.Parse(result.Replace("|", "\t")).Rows[0][0]);
    }

    [Fact]
    public void Zeilenumbruch_in_der_Zelle_wird_je_nach_Modus_behandelt()
    {
        var table = Parse("\"Zeile1\r\nZeile2\"\tb\r\n");

        Assert.Equal("\"Zeile1\r\nZeile2\"|b", TableFormatter.Format(table, Pipe(newlines: NewlineMode.Quoten)));
        Assert.Equal("Zeile1 Zeile2|b", TableFormatter.Format(table, Pipe(newlines: NewlineMode.DurchLeerzeichen)));
        Assert.Equal("Zeile1\\nZeile2|b", TableFormatter.Format(table, Pipe(newlines: NewlineMode.AlsEscapeSequenz)));
    }

    [Fact]
    public void Csv_folgt_RFC_4180()
    {
        var profile = new FormatProfile { Delimiter = ",", Quoting = QuoteMode.NurWennNoetig };
        var result = TableFormatter.Format(Parse("\"Meier, Hans\"\t42\r\n"), profile);

        Assert.Equal("\"Meier, Hans\",42", result);
    }

    [Fact]
    public void Tab_Profil_stellt_das_Original_wieder_her()
    {
        const string original = "a\tb\r\nc\td";
        var profile = new FormatProfile { Delimiter = "\t", Quoting = QuoteMode.NurWennNoetig };

        Assert.Equal(original, TableFormatter.Format(Parse(original), profile));
    }

    [Fact]
    public void Einzelne_Spalte_wird_zur_Aufzaehlung()
    {
        var profile = new FormatProfile { Delimiter = "|", JoinSingleColumn = true };

        Assert.Equal("a|b|c", TableFormatter.Format(Parse("a\r\nb\r\nc\r\n"), profile));
    }

    [Fact]
    public void Einzelne_Spalte_bleibt_ohne_die_Option_mehrzeilig()
    {
        var profile = new FormatProfile { Delimiter = "|", JoinSingleColumn = false };

        Assert.Equal("a\r\nb\r\nc", TableFormatter.Format(Parse("a\r\nb\r\nc\r\n"), profile));
    }

    [Fact]
    public void Aufzaehlung_ueberspringt_leere_Zellen()
    {
        var profile = new FormatProfile { Delimiter = "|", JoinSingleColumn = true };

        Assert.Equal("a|c", TableFormatter.Format(Parse("a\r\n\r\nc\r\n"), profile));
    }

    [Fact]
    public void Mehrspaltige_Auswahl_bleibt_von_der_Option_unberuehrt()
    {
        var profile = new FormatProfile { Delimiter = "|", JoinSingleColumn = true };

        Assert.Equal("a|b\r\nc|d", TableFormatter.Format(Parse("a\tb\r\nc\td\r\n"), profile));
    }

    [Fact]
    public void Markdown_erzeugt_Kopfzeile_und_Trennzeile()
    {
        var profile = new FormatProfile { Kind = OutputKind.Markdown, PadColumns = false };
        var result = TableFormatter.Format(Parse("Name\tMenge\r\nRohr\t3\r\n"), profile);

        Assert.Equal("| Name | Menge |\r\n| --- | --- |\r\n| Rohr | 3 |", result);
    }

    [Fact]
    public void Markdown_maskiert_Pipes_und_Umbrueche()
    {
        var profile = new FormatProfile { Kind = OutputKind.Markdown, PadColumns = false };
        var result = TableFormatter.Format(Parse("a\tb\r\n\"x|y\"\t\"1\r\n2\"\r\n"), profile);

        Assert.Contains("x\\|y", result);
        Assert.Contains("1<br>2", result);
    }

    [Fact]
    public void Markdown_fuellt_Spalten_auf()
    {
        var profile = new FormatProfile { Kind = OutputKind.Markdown, PadColumns = true };
        var result = TableFormatter.Format(Parse("Name\tX\r\nRohrzange\t1\r\n"), profile);

        Assert.Equal("| Name      | X   |\r\n| --------- | --- |\r\n| Rohrzange | 1   |", result);
    }

    [Fact]
    public void Sql_einspaltig_ergibt_eine_IN_Liste()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList };
        var result = TableFormatter.Format(Parse("A100\r\nB200\r\n"), profile);

        Assert.Equal("'A100', 'B200'", result);
    }

    [Fact]
    public void Sql_behaelt_fuehrende_Nullen_durch_Quoten()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList, SqlQuoteNumbers = false };

        Assert.Equal("'0815'", TableFormatter.Format(Parse("0815"), profile));
    }

    [Fact]
    public void Sql_verdoppelt_Apostrophe()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList };
        var result = TableFormatter.Format(Parse("O'Brien\r\n"), profile);

        Assert.Equal("'O''Brien'", result);
    }

    [Fact]
    public void Sql_laesst_echte_Zahlen_unquotiert_deutsche_Dezimalzahlen_aber_nicht()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList, SqlQuoteNumbers = false };

        Assert.Equal("12.90", TableFormatter.Format(Parse("12.90"), profile));
        Assert.Equal("'12,90'", TableFormatter.Format(Parse("12,90"), profile));
        Assert.Equal("-5", TableFormatter.Format(Parse("-5"), profile));
    }

    [Fact]
    public void Sql_kann_Zahlen_auf_Wunsch_quoten()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList, SqlQuoteNumbers = true };

        Assert.Equal("'4711'", TableFormatter.Format(Parse("4711"), profile));
    }

    [Fact]
    public void Sql_mehrspaltig_ergibt_Tupel()
    {
        var profile = new FormatProfile { Kind = OutputKind.SqlInList };
        var result = TableFormatter.Format(Parse("a\t1\r\nb\t2\r\n"), profile);

        Assert.Equal("('a', 1),\r\n('b', 2)", result);
    }

    [Fact]
    public void Json_nutzt_die_Kopfzeile_als_Schluessel()
    {
        var profile = new FormatProfile { Kind = OutputKind.Json };
        var result = TableFormatter.Format(Parse("Name\tMenge\r\nRohr\t3\r\n"), profile);

        Assert.Contains("\"Name\": \"Rohr\"", result);
        Assert.Contains("\"Menge\": \"3\"", result);
    }

    [Fact]
    public void Json_benennt_leere_und_doppelte_Kopfzellen_um()
    {
        var profile = new FormatProfile { Kind = OutputKind.Json };
        var result = TableFormatter.Format(Parse("Name\t\tName\r\na\tb\tc\r\n"), profile);

        Assert.Contains("\"Name\":", result);
        Assert.Contains("\"spalte_2\":", result);
        Assert.Contains("\"Name_2\":", result);
    }

    [Fact]
    public void Json_haelt_Umlaute_lesbar()
    {
        var profile = new FormatProfile { Kind = OutputKind.Json };
        var result = TableFormatter.Format(Parse("Größe\r\nübergroß\r\n"), profile);

        Assert.Contains("übergroß", result);
        Assert.DoesNotContain("\\u", result);
    }

    [Fact]
    public void Json_ohne_Kopfzeile_ergibt_verschachtelte_Arrays()
    {
        var profile = new FormatProfile { Kind = OutputKind.Json, UseHeaderRow = false };
        var result = TableFormatter.Format(Parse("a\tb\r\nc\td\r\n"), profile);

        var normalised = result.Replace("\r\n", "\n").Replace(" ", "").Replace("\n", "");
        Assert.Equal("[[\"a\",\"b\"],[\"c\",\"d\"]]", normalised);
    }

    [Fact]
    public void Leere_Tabelle_ergibt_leeren_Text()
    {
        Assert.Equal(string.Empty, TableFormatter.Format(TableData.Empty, Pipe()));
    }

    [Theory]
    [InlineData("\\t", "\t")]
    [InlineData("\\n", "\n")]
    [InlineData("|", "|")]
    [InlineData(" -- ", " -- ")]
    [InlineData("\\\\", "\\")]
    public void Eigene_Trennzeichen_verstehen_Escape_Sequenzen(string input, string expected)
    {
        Assert.Equal(expected, TableFormatter.UnescapeDelimiter(input));
    }
}
