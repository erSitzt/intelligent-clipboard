using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

internal static class PasteInjector
{
    /// <summary>
    /// Schickt ein Ctrl+V an das Fenster im Vordergrund.
    /// </summary>
    /// <remarks>
    /// Der Nutzer hält beim Auslösen oft noch Tasten gedrückt – bei Ctrl+Shift+V sicher.
    /// Würde dann einfach Ctrl+V gesendet, käme beim Ziel Ctrl+Shift+V an. Darum wird kurz
    /// gewartet, bis Umschalt und Alt losgelassen sind, und der Strg-Zustand wird übernommen
    /// statt blind gesetzt.
    /// </remarks>
    public static async Task SendPasteAsync(CancellationToken cancellationToken = default)
    {
        await WaitForModifiersReleasedAsync(cancellationToken).ConfigureAwait(true);

        var controlHeld = IsDown(NativeMethods.VK_CONTROL);
        var inputs = new List<NativeMethods.INPUT>(4);

        if (!controlHeld)
            inputs.Add(Key(NativeMethods.VK_CONTROL, keyUp: false));

        inputs.Add(Key(NativeMethods.VK_V, keyUp: false));
        inputs.Add(Key(NativeMethods.VK_V, keyUp: true));

        if (!controlHeld)
            inputs.Add(Key(NativeMethods.VK_CONTROL, keyUp: true));

        var array = inputs.ToArray();
        var sent = NativeMethods.SendInput((uint)array.Length, array, System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.INPUT>());
        if (sent != array.Length)
            Log.Warn($"Nur {sent} von {array.Length} Tastendrücken konnten gesendet werden – läuft das Ziel als Administrator?");
    }

    private static async Task WaitForModifiersReleasedAsync(CancellationToken cancellationToken)
    {
        for (var waited = 0; waited < 500; waited += 15)
        {
            if (!IsDown(NativeMethods.VK_SHIFT) && !IsDown(NativeMethods.VK_MENU))
                return;

            await Task.Delay(15, cancellationToken).ConfigureAwait(true);
        }

        // Nicht losgelassen: Umschalt und Alt aktiv aufheben, sonst verfälschen sie das Einfügen.
        var release = new[]
        {
            Key(NativeMethods.VK_SHIFT, keyUp: true),
            Key(NativeMethods.VK_MENU, keyUp: true),
        };
        NativeMethods.SendInput((uint)release.Length, release, System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static NativeMethods.INPUT Key(int virtualKey, bool keyUp) => new()
    {
        type = NativeMethods.INPUT_KEYBOARD,
        U = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = (ushort)virtualKey,
                wScan = 0,
                dwFlags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0,
                time = 0,
                dwExtraInfo = NativeMethods.InjectionTag,
            },
        },
    };

    private static bool IsDown(int virtualKey) => (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;
}
