using System.Diagnostics;
using IntelligentClipboard.App.Forms;
using IntelligentClipboard.Core;

namespace IntelligentClipboard.App;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly AppSettings _settings;
    private readonly MessageWindow _window;
    private readonly ClipboardWatcher _watcher;
    private readonly KeyboardHook _hook;
    private readonly HotkeyManager _hotkeys;
    private readonly PasteFlowController _flow;
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _activeItem;
    private readonly ToolStripMenuItem _hookItem;
    private readonly ToolStripMenuItem _defaultFormatItem;
    private Icon _icon;
    private bool _paused;

    public TrayApplicationContext(AppSettings settings)
    {
        _settings = settings;
        _window = new MessageWindow();
        _watcher = new ClipboardWatcher(_settings, _window.Handle);
        _hook = new KeyboardHook(_window.Handle);
        _hotkeys = new HotkeyManager(_window.Handle);
        _flow = new PasteFlowController(_settings, _watcher);

        _window.ClipboardUpdated += OnClipboardUpdated;
        _window.PasteRequested += OnPasteRequested;
        _window.HotkeyPressed += OnHotkeyPressed;

        _activeItem = new ToolStripMenuItem("Aktiv", null, (_, _) => TogglePaused()) { CheckOnClick = false };
        _hookItem = new ToolStripMenuItem("Strg+V abfangen", null, (_, _) => ToggleHook());
        _defaultFormatItem = new ToolStripMenuItem("Standardformat");

        var menu = new ContextMenuStrip();
        menu.Items.Add(_activeItem);
        menu.Items.Add(_hookItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_defaultFormatItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Einstellungen …", null, (_, _) => ShowSettings()));
        menu.Items.Add(new ToolStripMenuItem("Protokoll öffnen", null, (_, _) => OpenLog()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Beenden", null, (_, _) => ExitApplication()));
        menu.Opening += (_, _) => BuildFormatMenu();

        _icon = TrayIconFactory.Create(active: true);
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            ContextMenuStrip = menu,
            Visible = true,
            Text = "Intelligent Clipboard",
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();

        BuildFormatMenu();
        ApplyState();
        _watcher.Refresh();

        Log.Info("Gestartet");
        ShowFirstRunHint();
    }

    private void OnClipboardUpdated()
    {
        _watcher.Refresh();
        UpdateTooltip();
    }

    private async void OnPasteRequested()
    {
        await _flow.RunAsync(PasteTrigger.AbgefangenesEinfuegen);
    }

    private async void OnHotkeyPressed(int id)
    {
        var trigger = id == HotkeyManager.QuickHotkeyId
            ? PasteTrigger.OhneAbfrage
            : PasteTrigger.AbfrageErzwungen;

        await _flow.RunAsync(trigger);
    }

    private void TogglePaused()
    {
        _paused = !_paused;
        ApplyState();
        Log.Info(_paused ? "Pausiert" : "Wieder aktiv");
    }

    private void ToggleHook()
    {
        _settings.HookEnabled = !_settings.HookEnabled;
        _settings.Save();
        ApplyState();
    }

    /// <summary>Bringt Hook, Tastenkürzel, Symbol und Menü mit den Einstellungen in Einklang.</summary>
    private void ApplyState()
    {
        var active = !_paused;

        if (active && _settings.HookEnabled)
            _hook.Install();
        else
            _hook.Uninstall();

        if (active && _settings.PickerHotkeyEnabled)
            _hotkeys.RegisterPicker();
        else
            _hotkeys.Unregister(HotkeyManager.PickerHotkeyId);

        if (active && _settings.QuickHotkeyEnabled)
            _hotkeys.RegisterQuick();
        else
            _hotkeys.Unregister(HotkeyManager.QuickHotkeyId);

        HookState.Active = active && _settings.HookEnabled;

        _activeItem.Checked = active;
        _activeItem.Text = active ? "Aktiv" : "Pausiert";
        _hookItem.Checked = _settings.HookEnabled;
        _hookItem.Enabled = active;

        var previous = _icon;
        _icon = TrayIconFactory.Create(active);
        _notifyIcon.Icon = _icon;
        previous.Dispose();

        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        var state = _paused ? "pausiert" : _settings.HookEnabled ? "aktiv" : "nur Tastenkürzel";
        var content = _watcher.Current.Kind switch
        {
            ClipboardKind.Tabellenprogramm => " – Tabelle erkannt",
            ClipboardKind.GenerischTabellarisch => " – Spalten erkannt",
            _ => string.Empty,
        };

        // Der Text im Infobereich ist auf 63 Zeichen begrenzt.
        var text = $"Intelligent Clipboard ({state}){content}";
        _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
    }

    private void BuildFormatMenu()
    {
        _defaultFormatItem.DropDownItems.Clear();
        foreach (var profile in _settings.Profiles)
        {
            var item = new ToolStripMenuItem(profile.Label)
            {
                Checked = profile.Id == _settings.LastProfileId,
                Tag = profile,
            };
            item.Click += (_, _) =>
            {
                _settings.LastProfileId = profile.Id;
                _settings.Save();
            };
            _defaultFormatItem.DropDownItems.Add(item);
        }
    }

    private void ShowSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog() != DialogResult.OK)
            return;

        _settings.Save();
        ApplyState();
        _watcher.Refresh();
    }

    private void OpenLog()
    {
        try
        {
            if (!File.Exists(Log.FilePath))
                Log.Info("Protokoll geöffnet");

            Process.Start(new ProcessStartInfo(Log.FilePath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Error("Protokoll konnte nicht geöffnet werden", ex);
            MessageBox.Show($"Protokoll konnte nicht geöffnet werden:\n{ex.Message}",
                "Intelligent Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowFirstRunHint()
    {
        var marker = Path.Combine(AppPaths.DataDirectory, ".begruesst");
        if (File.Exists(marker))
            return;

        try
        {
            File.WriteAllText(marker, DateTime.Now.ToString("O"));
        }
        catch
        {
            // Der Hinweis ist nicht wichtig genug, um darüber zu stolpern.
        }

        _notifyIcon.ShowBalloonTip(
            8000,
            "Intelligent Clipboard läuft",
            "Kopieren Sie einen Bereich in Excel und drücken Sie Strg+V – die Formatabfrage erscheint automatisch.",
            ToolTipIcon.Info);
    }

    private void ExitApplication()
    {
        Log.Info("Wird beendet");
        _notifyIcon.Visible = false;
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hook.Dispose();
            _hotkeys.Dispose();
            _watcher.Dispose();
            _window.Dispose();
            _notifyIcon.Dispose();
            _icon.Dispose();
        }

        base.Dispose(disposing);
    }
}
