namespace IntelligentClipboard.App;

/// <summary>
/// Die einzigen Daten, die der Tastatur-Hook lesen darf. Bewusst statisch und primitiv:
/// die Hook-Prozedur hat nur wenige hundert Millisekunden Zeit, bevor Windows sie
/// kommentarlos aushängt – dort darf nichts gesperrt, geparst oder abgefragt werden.
/// </summary>
internal static class HookState
{
    private static volatile bool _active;
    private static volatile bool _clipboardIsTabular;
    private static volatile bool _injecting;
    private static volatile bool _pickerOpen;

    /// <summary>App läuft, ist nicht pausiert und das Abfangen ist eingeschaltet.</summary>
    public static bool Active { get => _active; set => _active = value; }

    public static bool ClipboardIsTabular { get => _clipboardIsTabular; set => _clipboardIsTabular = value; }

    /// <summary>Wir senden gerade selbst Tastendrücke.</summary>
    public static bool Injecting { get => _injecting; set => _injecting = value; }

    public static bool PickerOpen { get => _pickerOpen; set => _pickerOpen = value; }

    public static bool ShouldSwallowPaste => _active && _clipboardIsTabular && !_injecting && !_pickerOpen;
}
