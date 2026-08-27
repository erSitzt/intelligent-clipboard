using System.Runtime.InteropServices;
using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

/// <summary>
/// Globaler Tastatur-Hook, der ein Ctrl+V schluckt, wenn tabellarische Daten in der
/// Zwischenablage liegen.
/// </summary>
/// <remarks>
/// Die Hook-Prozedur läuft in jedem Tastendruck des gesamten Systems. Windows räumt einen Hook
/// wortlos ab, wenn er länger als <c>LowLevelHooksTimeout</c> (Vorgabe 300 ms) braucht. Deshalb
/// werden hier ausschließlich Feldvergleiche gemacht; jede echte Arbeit wandert per
/// <c>PostMessage</c> auf den Oberflächen-Thread.
/// </remarks>
internal sealed class KeyboardHook : IDisposable
{
    // Der Delegat muss am Leben bleiben, solange der Hook hängt. Wird er eingesammelt,
    // ruft Windows in freigegebenen Speicher – der Prozess stirbt ohne Meldung.
    private readonly NativeMethods.LowLevelKeyboardProc _proc;
    private readonly IntPtr _targetWindow;
    private IntPtr _handle;
    private bool _swallowNextKeyUp;

    public KeyboardHook(IntPtr targetWindow)
    {
        _targetWindow = targetWindow;
        _proc = HookProc;
    }

    public bool IsInstalled => _handle != IntPtr.Zero;

    public bool Install()
    {
        if (IsInstalled)
            return true;

        _handle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL,
            _proc,
            NativeMethods.GetModuleHandle(null),
            0);

        if (_handle == IntPtr.Zero)
        {
            Log.Error($"Tastatur-Hook konnte nicht gesetzt werden (Fehler {Marshal.GetLastWin32Error()})");
            return false;
        }

        Log.Info("Tastatur-Hook gesetzt");
        return true;
    }

    public void Uninstall()
    {
        if (!IsInstalled)
            return;

        NativeMethods.UnhookWindowsHookEx(_handle);
        _handle = IntPtr.Zero;
        _swallowNextKeyUp = false;
        Log.Info("Tastatur-Hook entfernt");
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        // Niemals eine Ausnahme aus der Hook-Prozedur herauslassen.
        try
        {
            if (nCode >= 0 && ShouldSwallow(wParam, lParam, out var isKeyUp))
            {
                if (!isKeyUp)
                {
                    _swallowNextKeyUp = true;
                    PostMessage(_targetWindow, NativeMethods.WM_PASTE_REQUESTED, IntPtr.Zero, IntPtr.Zero);
                }

                return 1; // verschluckt
            }
        }
        catch
        {
            // ignorieren – lieber ein durchgereichtes Ctrl+V als ein toter Hook
        }

        return NativeMethods.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
    }

    private bool ShouldSwallow(IntPtr wParam, IntPtr lParam, out bool isKeyUp)
    {
        isKeyUp = false;

        var message = (int)wParam;
        var down = message is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN;
        var up = message is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP;
        if (!down && !up)
            return false;

        var info = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
        if (info.vkCode != NativeMethods.VK_V)
            return false;

        // Unsere eigenen Tastendrücke laufen hier ebenfalls durch – zweifach abgesichert.
        if (info.dwExtraInfo == NativeMethods.InjectionTag || (info.flags & NativeMethods.LLKHF_INJECTED) != 0)
            return false;

        if (up)
        {
            if (!_swallowNextKeyUp)
                return false;

            _swallowNextKeyUp = false;
            isKeyUp = true;
            return true;
        }

        if (!HookState.ShouldSwallowPaste)
            return false;

        // Genau Strg gedrückt: Umschalt, Alt und Windows sind eigene Tastenkürzel.
        if (!IsDown(NativeMethods.VK_CONTROL))
            return false;

        return !IsDown(NativeMethods.VK_SHIFT)
               && !IsDown(NativeMethods.VK_MENU)
               && !IsDown(NativeMethods.VK_LWIN)
               && !IsDown(NativeMethods.VK_RWIN);
    }

    private static bool IsDown(int virtualKey) => (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public void Dispose() => Uninstall();
}
