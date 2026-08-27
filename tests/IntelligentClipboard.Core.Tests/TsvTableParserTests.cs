using IntelligentClipboard.Core;
using Xunit;

namespace IntelligentClipboard.Core.Tests;

public class TsvTableParserTests
{
    [Fact]
    public void Parst_einfachen_Bereich()
    {
        var table = TsvTableParser.Parse("Artikel\tMenge\tPreis\r\n4711\t3\t12,90\r\n");

        Assert.Equal(2, table.RowCount);
        Assert.Equal(3, table.ColumnCount);
        Assert.False(table.IsRagged);
        Assert.Equal(new[] { "Artikel", "Menge", "Preis" }, table.Rows[0]);
        Assert.Equal(new[] { "4711", "3", "12,90" }, table.Rows[1]);
    }

    [Fact]
    public void Abschliessender_Umbruch_erzeugt_keine_Leerzeile()
    {
        Assert.Equal(1, TsvTableParser.Parse("a\tb\r\n").RowCount);
        Assert.Equal(1, TsvTableParser.Parse("a\tb\n").RowCount);
        Assert.Equal(1, TsvTableParser.Parse("a\tb").RowCount);
    }

    [Fact]
    public void Gequotete_Zelle_mit_Tabulator_bleibt_eine_Zelle()
    {
        var table = TsvTableParser.Parse("\"links\trechts\"\tB\r\n");

        Assert.Equal(2, table.ColumnCount);
        Assert.Equal("links\trechts", table.Rows[0][0]);
        Assert.Equal("B", table.Rows[0][1]);
    }

    [Fact]
    public void Gequotete_Zelle_mit_Zeilenumbruch_bleibt_eine_Zeile()
    {
        var table = TsvTableParser.Parse("\"Zeile1\r\nZeile2\"\tB\r\nC\tD\r\n");

        Assert.Equal(2, table.RowCount);
        Assert.Equal("Zeile1\r\nZeile2", table.Rows[0][0]);
        Assert.Equal(new[] { "C", "D" }, table.Rows[1]);
        Assert.True(table.HasMultilineCell);
    }

    [Fact]
    public void Verdoppelte_Anfuehrungszeichen_werden_entdoppelt()
    {
        var table = TsvTableParser.Parse("\"sagt \"\"hallo\"\"\"\tB\r\n");

        Assert.Equal("sagt \"hallo\"", table.Rows[0][0]);
    }

    [Fact]
    public void Einzelne_Zelle()
    {
        var table = TsvTableParser.Parse("4711");

        Assert.Equal(1, table.RowCount);
        Assert.Equal(1, table.ColumnCount);
        Assert.Equal("4711", table.Rows[0][0]);
    }

    [Fact]
    public void Einzelne_Spalte_mehrere_Zeilen()
    {
        var table = TsvTableParser.Parse("a\r\nb\r\nc\r\n");

        Assert.Equal(3, table.RowCount);
        Assert.Equal(1, table.ColumnCount);
    }

    [Fact]
    public void Unterschiedlich_lange_Zeilen_werden_als_ragged_erkannt()
    {
        var table = TsvTableParser.Parse("a\tb\tc\r\nd\te\r\n");

        Assert.True(table.IsRagged);
        Assert.Equal(3, table.ColumnCount);
        Assert.Equal(string.Empty, table.Cell(1, 2));
    }

    [Fact]
    public void Leere_Zellen_bleiben_erhalten()
    {
        var table = TsvTableParser.Parse("a\t\tc\r\n");

        Assert.Equal(new[] { "a", "", "c" }, table.Rows[0]);
    }

    [Fact]
    public void Abschliessender_Tabulator_erzeugt_leere_letzte_Zelle()
    {
        var table = TsvTableParser.Parse("a\tb\t");

        Assert.Equal(new[] { "a", "b", "" }, table.Rows[0]);
    }

    [Fact]
    public void Leerer_Text_ergibt_leere_Tabelle()
    {
        Assert.True(TsvTableParser.Parse("").IsEmpty);
        Assert.True(TsvTableParser.Parse(null).IsEmpty);
    }

    [Fact]
    public void Text_ohne_Quotes_mit_Anfuehrungszeichen_in_der_Mitte_bleibt_woertlich()
    {
        var table = TsvTableParser.Parse("5\" Rohr\tB");

        Assert.Equal("5\" Rohr", table.Rows[0][0]);
    }
}
