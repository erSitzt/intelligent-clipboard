using System.Runtime.InteropServices;
using IntelligentClipboard.App.Interop;

namespace IntelligentClipboard.App;

internal sealed class HotkeyManager(IntPtr hwnd) : IDisposable
{
    public const int PickerHotkeyId = 1;
    public const int QuickHotkeyId = 2;

    private readonly List<int> _registered = [];

    /// <summary>Ctrl+Shift+V – Abfrage erzwingen, unabhängig vom Hook.</summary>
    public bool RegisterPicker() =>
        Register(PickerHotkeyId, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT, "Strg+Umschalt+V");

    /// <summary>Ctrl+Alt+V – sofort im zuletzt gewählten Format einfügen.</summary>
    public bool RegisterQuick() =>
        Register(QuickHotkeyId, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, "Strg+Alt+V");

    private bool Register(int id, uint modifiers, string description)
    {
        if (_registered.Contains(id))
            return true;

        if (!NativeMethods.RegisterHotKey(hwnd, id, modifiers | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_V))
        {
            Log.Warn($"Tastenkürzel {description} ist belegt (Fehler {Marshal.GetLastWin32Error()})");
            return false;
        }

        _registered.Add(id);
        Log.Info($"Tastenkürzel {description} registriert");
        return true;
    }

    public void Unregister(int id)
    {
        if (!_registered.Remove(id))
            return;

        NativeMethods.UnregisterHotKey(hwnd, id);
    }

    public void Dispose()
    {
        foreach (var id in _registered.ToArray())
            NativeMethods.UnregisterHotKey(hwnd, id);

        _registered.Clear();
    }
}
