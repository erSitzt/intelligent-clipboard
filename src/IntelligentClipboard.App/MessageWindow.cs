using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

/// <summary>
/// Unsichtbares Fenster als Empfänger für Zwischenablage-Meldungen, Hotkeys und die
/// Anforderung aus dem Tastatur-Hook.
/// </summary>
internal sealed class MessageWindow : NativeWindow, IDisposable
{
    public MessageWindow()
    {
        CreateHandle(new CreateParams { Caption = "IntelligentClipboardMessageWindow" });
    }

    public event Action? ClipboardUpdated;

    public event Action<int>? HotkeyPressed;

    public event Action? PasteRequested;

    protected override void WndProc(ref Message m)
    {
        try
        {
            switch (m.Msg)
            {
                case NativeMethods.WM_CLIPBOARDUPDATE:
                    ClipboardUpdated?.Invoke();
                    break;

                case NativeMethods.WM_HOTKEY:
                    HotkeyPressed?.Invoke((int)m.WParam);
                    break;

                case NativeMethods.WM_PASTE_REQUESTED:
                    PasteRequested?.Invoke();
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error("Fehler in der Fensterprozedur", ex);
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (Handle != IntPtr.Zero)
            DestroyHandle();
    }
}
