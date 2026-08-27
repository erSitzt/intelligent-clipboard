using IntelligentClipboard.Core;

namespace IntelligentClipboard.App;

/// <summary>Zustand der Zwischenablage zum Zeitpunkt der letzten Änderung.</summary>
internal sealed record ClipboardSnapshot(
    uint Sequence,
    ClipboardKind Kind,
    string Text,
    IReadOnlyList<string> Formats)
{
    public static readonly ClipboardSnapshot Empty =
        new(0, ClipboardKind.NichtTabellarisch, string.Empty, []);

    public bool IsTabular => Kind != ClipboardKind.NichtTabellarisch;
}
