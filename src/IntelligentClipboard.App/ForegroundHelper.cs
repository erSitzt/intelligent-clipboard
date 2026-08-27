using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

internal static class ForegroundHelper
{
    /// <summary>
    /// Holt ein Fenster in den Vordergrund. Windows verweigert das normalerweise Programmen ohne
    /// Eingabefokus; der übliche Weg ist, sich kurz an die Eingabewarteschlange des aktuellen
    /// Vordergrundfensters anzuhängen.
    /// </summary>
    public static bool Activate(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !NativeMethods.IsWindow(hwnd))
            return false;

        if (NativeMethods.GetForegroundWindow() == hwnd)
            return true;

        var foreground = NativeMethods.GetForegroundWindow();
        var foregroundThread = foreground == IntPtr.Zero
            ? 0
            : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        var ownThread = NativeMethods.GetCurrentThreadId();

        var attached = foregroundThread != 0
                       && foregroundThread != ownThread
                       && NativeMethods.AttachThreadInput(ownThread, foregroundThread, true);

        try
        {
            return NativeMethods.SetForegroundWindow(hwnd);
        }
        finally
        {
            if (attached)
                NativeMethods.AttachThreadInput(ownThread, foregroundThread, false);
        }
    }
}
