using IntelligentClipboard.Core;
using Xunit;

namespace IntelligentClipboard.Core.Tests;

public class TabularHeuristicsTests
{
    private static readonly string[] ExcelFormats = ["Biff12", "HTML Format", "Rich Text Format"];
    private static readonly string[] KeineFormate = ["System.String", "UnicodeText"];

    [Fact]
    public void Excel_Format_zaehlt_immer_als_Tabellenprogramm()
    {
        Assert.Equal(ClipboardKind.Tabellenprogramm,
            TabularHeuristics.Classify(ExcelFormats, "a\tb\r\n"));
    }

    [Fact]
    public void Excel_Spalte_ohne_Tabulator_zaehlt_ebenfalls()
    {
        Assert.Equal(ClipboardKind.Tabellenprogramm,
            TabularHeuristics.Classify(ExcelFormats, "4711\r\n0815\r\n"));
    }

    [Fact]
    public void Einzelne_Zelle_ohne_Umbruch_wird_nicht_abgefangen()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch,
            TabularHeuristics.Classify(ExcelFormats, "4711"));
    }

    [Fact]
    public void Fliesstext_mit_einem_Tabulator_ist_keine_Tabelle()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch,
            TabularHeuristics.Classify(KeineFormate, "Hinweis:\tbitte pruefen"));
    }

    [Fact]
    public void Mehrzeiliger_Text_ohne_Tabulator_ist_keine_Tabelle()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch,
            TabularHeuristics.Classify(KeineFormate, "erste Zeile\r\nzweite Zeile\r\ndritte Zeile"));
    }

    [Fact]
    public void Gleichmaessige_Spalten_ohne_Excel_gelten_als_generisch()
    {
        Assert.Equal(ClipboardKind.GenerischTabellarisch,
            TabularHeuristics.Classify(KeineFormate, "a\tb\r\nc\td\r\n"));
    }

    [Fact]
    public void Ungleichmaessige_Spalten_ohne_Excel_gelten_nicht()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch,
            TabularHeuristics.Classify(KeineFormate, "a\tb\tc\r\nd\te\r\n"));
    }

    [Fact]
    public void Generische_Erkennung_laesst_sich_abschalten()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch,
            TabularHeuristics.Classify(KeineFormate, "a\tb\r\nc\td\r\n", allowGeneric: false));
    }

    [Fact]
    public void Leerer_Inhalt_ist_nie_tabellarisch()
    {
        Assert.Equal(ClipboardKind.NichtTabellarisch, TabularHeuristics.Classify(ExcelFormats, ""));
        Assert.Equal(ClipboardKind.NichtTabellarisch, TabularHeuristics.Classify(ExcelFormats, null));
    }
}
