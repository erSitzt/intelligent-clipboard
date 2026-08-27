using System.Drawing;
using IntelligentClipboard.Core;
using IntelligentClipboard.Core.Formatting;

namespace IntelligentClipboard.App.Forms;

internal sealed class SettingsForm : Form
{
    private sealed record Choice<T>(T Value, string Text)
    {
        public override string ToString() => Text;
    }

    private readonly AppSettings _settings;

    private readonly CheckBox _hookEnabled = new() { Text = "Strg+V abfangen, wenn Tabellendaten erkannt werden", AutoSize = true };
    private readonly CheckBox _allowGeneric = new() { Text = "Auch Spaltentext ohne erkennbare Excel-Herkunft abfangen", AutoSize = true };
    private readonly CheckBox _askOnce = new() { Text = "Bei mehrfachem Einfügen derselben Kopie nur einmal fragen", AutoSize = true };
    private readonly CheckBox _restore = new() { Text = "Ursprünglichen Inhalt danach wiederherstellen", AutoSize = true };
    private readonly CheckBox _restoreAll = new() { Text = "Dabei alle Formate sichern (genauer, braucht mehr Speicher)", AutoSize = true };
    private readonly NumericUpDown _restoreDelay = new() { Minimum = 0, Maximum = 5000, Increment = 50, Width = 90 };
    private readonly CheckBox _pickerHotkey = new() { Text = "Strg+Umschalt+V: Abfrage erzwingen", AutoSize = true };
    private readonly CheckBox _quickHotkey = new() { Text = "Strg+Alt+V: ohne Abfrage im zuletzt gewählten Format einfügen", AutoSize = true };
    private readonly CheckBox _autostart = new() { Text = "Mit Windows starten", AutoSize = true };

    private readonly ComboBox _profileList = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly TextBox _delimiter = new() { Width = 90 };
    private readonly ComboBox _quoting = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly ComboBox _newlines = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly CheckBox _joinSingleColumn = new() { Text = "Einzelne Spalte zu einer Zeile zusammenfassen", AutoSize = true };
    private readonly CheckBox _useHeaderRow = new() { Text = "Erste Zeile als Kopfzeile verwenden (Markdown, JSON)", AutoSize = true };
    private readonly CheckBox _padColumns = new() { Text = "Markdown-Spalten auf gleiche Breite auffüllen", AutoSize = true };
    private readonly CheckBox _sqlQuoteNumbers = new() { Text = "In der SQL-Liste auch Zahlen quoten", AutoSize = true };
    private readonly Label _delimiterLabel = new() { Text = "Trennzeichen:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) };

    private FormatProfile? _current;

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;

        Text = "Intelligent Clipboard – Einstellungen";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(620, 690);
        Padding = new Padding(12);
        AutoScaleMode = AutoScaleMode.Dpi;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, AutoSize = true };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(BuildBehaviourGroup(), 0, 0);
        root.Controls.Add(BuildHotkeyGroup(), 0, 1);
        root.Controls.Add(BuildProfileGroup(), 0, 2);
        root.Controls.Add(BuildButtons(), 0, 3);
        Controls.Add(root);

        LoadSettings();
    }

    private Control BuildBehaviourGroup()
    {
        var delayRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(20, 2, 3, 3),
        };
        delayRow.Controls.Add(new Label { Text = "Wartezeit davor:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        delayRow.Controls.Add(_restoreDelay);
        delayRow.Controls.Add(new Label { Text = "ms", AutoSize = true, Margin = new Padding(3, 6, 3, 3) });

        var panel = Stack(
            _hookEnabled,
            _allowGeneric,
            _askOnce,
            _restore,
            Indent(_restoreAll),
            delayRow);

        return Group("Verhalten", panel);
    }

    private Control BuildHotkeyGroup() =>
        Group("Tastenkürzel und Start", Stack(_pickerHotkey, _quickHotkey, _autostart));

    private Control BuildProfileGroup()
    {
        _profileList.SelectedIndexChanged += (_, _) => SwitchProfile();

        _quoting.Items.AddRange(
        [
            new Choice<QuoteMode>(QuoteMode.NurWennNoetig, "nur wenn nötig (empfohlen)"),
            new Choice<QuoteMode>(QuoteMode.Immer, "immer"),
            new Choice<QuoteMode>(QuoteMode.Nie, "nie – kollidierende Zeichen ersetzen"),
        ]);

        _newlines.Items.AddRange(
        [
            new Choice<NewlineMode>(NewlineMode.Quoten, "Zelle quoten, Umbruch bleibt erhalten"),
            new Choice<NewlineMode>(NewlineMode.DurchLeerzeichen, "durch ein Leerzeichen ersetzen"),
            new Choice<NewlineMode>(NewlineMode.AlsEscapeSequenz, "als \\n schreiben"),
        ]);

        var selectRow = Row(new Label { Text = "Format:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) }, _profileList);
        var delimiterRow = Row(_delimiterLabel, _delimiter,
            new Label { Text = "(\\t für Tabulator)", AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 6, 3, 3) });
        var quotingRow = Row(new Label { Text = "Anführungszeichen:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) }, _quoting);
        var newlineRow = Row(new Label { Text = "Umbruch in der Zelle:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) }, _newlines);

        return Group("Formate", Stack(
            selectRow,
            delimiterRow,
            quotingRow,
            newlineRow,
            _joinSingleColumn,
            _useHeaderRow,
            _padColumns,
            _sqlQuoteNumbers));
    }

    private Control BuildButtons()
    {
        var ok = new Button { Text = "&Übernehmen", DialogResult = DialogResult.OK, AutoSize = true, Margin = new Padding(6, 0, 0, 0) };
        var cancel = new Button { Text = "&Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true, Margin = new Padding(6, 0, 0, 0) };
        ok.Click += (_, _) => ApplySettings();

        AcceptButton = ok;
        CancelButton = cancel;

        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 8, 0, 0),
        };
        panel.Controls.Add(cancel);
        panel.Controls.Add(ok);
        return panel;
    }

    private void LoadSettings()
    {
        _hookEnabled.Checked = _settings.HookEnabled;
        _allowGeneric.Checked = _settings.AllowGenericTabular;
        _askOnce.Checked = _settings.AskOncePerCopy;
        _restore.Checked = _settings.RestoreOriginal;
        _restoreAll.Checked = _settings.RestoreAllFormats;
        _restoreDelay.Value = Math.Clamp(_settings.RestoreDelayMs, 0, 5000);
        _pickerHotkey.Checked = _settings.PickerHotkeyEnabled;
        _quickHotkey.Checked = _settings.QuickHotkeyEnabled;
        // Zentral verteilt steuert das Kästchen die benutzerseitige Abwahl, sonst den
        // Autostart-Eintrag des Benutzers selbst.
        if (Autostart.IsMachineWide)
        {
            _autostart.Text = "Mit Windows starten (zentral bereitgestellt)";
            _autostart.Checked = _settings.AutostartEnabled;
        }
        else
        {
            _autostart.Checked = Autostart.IsEnabledForUser;
        }

        _restore.CheckedChanged += (_, _) => UpdateRestoreEnabledState();
        UpdateRestoreEnabledState();

        foreach (var profile in _settings.Profiles)
            _profileList.Items.Add(profile.Label);

        var index = _settings.Profiles.FindIndex(p => p.Id == _settings.LastProfileId);
        _profileList.SelectedIndex = index >= 0 ? index : 0;
    }

    private void UpdateRestoreEnabledState()
    {
        _restoreAll.Enabled = _restore.Checked;
        _restoreDelay.Enabled = _restore.Checked;
    }

    private void SwitchProfile()
    {
        StoreCurrentProfile();

        var index = _profileList.SelectedIndex;
        if (index < 0 || index >= _settings.Profiles.Count)
            return;

        _current = _settings.Profiles[index];

        _delimiter.Text = _current.Delimiter
            .Replace("\t", "\\t", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
        _quoting.SelectedItem = _quoting.Items.Cast<Choice<QuoteMode>>().First(c => c.Value == _current.Quoting);
        _newlines.SelectedItem = _newlines.Items.Cast<Choice<NewlineMode>>().First(c => c.Value == _current.Newlines);
        _joinSingleColumn.Checked = _current.JoinSingleColumn;
        _useHeaderRow.Checked = _current.UseHeaderRow;
        _padColumns.Checked = _current.PadColumns;
        _sqlQuoteNumbers.Checked = _current.SqlQuoteNumbers;

        var delimited = _current.Kind == OutputKind.Delimited;
        _delimiter.Enabled = delimited;
        _delimiterLabel.Enabled = delimited;
        _quoting.Enabled = delimited;
        _newlines.Enabled = delimited;
        _joinSingleColumn.Enabled = delimited;
        _useHeaderRow.Enabled = _current.Kind is OutputKind.Markdown or OutputKind.Json;
        _padColumns.Enabled = _current.Kind == OutputKind.Markdown;
        _sqlQuoteNumbers.Enabled = _current.Kind == OutputKind.SqlInList;
    }

    private void StoreCurrentProfile()
    {
        if (_current is null)
            return;

        if (_current.Kind == OutputKind.Delimited)
        {
            var delimiter = TableFormatter.UnescapeDelimiter(_delimiter.Text);
            if (delimiter.Length > 0)
                _current.Delimiter = delimiter;
        }

        if (_quoting.SelectedItem is Choice<QuoteMode> quoting)
            _current.Quoting = quoting.Value;
        if (_newlines.SelectedItem is Choice<NewlineMode> newlines)
            _current.Newlines = newlines.Value;

        _current.JoinSingleColumn = _joinSingleColumn.Checked;
        _current.UseHeaderRow = _useHeaderRow.Checked;
        _current.PadColumns = _padColumns.Checked;
        _current.SqlQuoteNumbers = _sqlQuoteNumbers.Checked;
    }

    private void ApplySettings()
    {
        StoreCurrentProfile();

        _settings.HookEnabled = _hookEnabled.Checked;
        _settings.AllowGenericTabular = _allowGeneric.Checked;
        _settings.AskOncePerCopy = _askOnce.Checked;
        _settings.RestoreOriginal = _restore.Checked;
        _settings.RestoreAllFormats = _restoreAll.Checked;
        _settings.RestoreDelayMs = (int)_restoreDelay.Value;
        _settings.PickerHotkeyEnabled = _pickerHotkey.Checked;
        _settings.QuickHotkeyEnabled = _quickHotkey.Checked;

        if (Autostart.IsMachineWide)
            _settings.AutostartEnabled = _autostart.Checked;
        else if (_autostart.Checked != Autostart.IsEnabledForUser)
            Autostart.SetForUser(_autostart.Checked);
    }

    // ---- kleine Layout-Helfer ----------------------------------------------

    private static Control Group(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(10, 6, 10, 10),
            Margin = new Padding(0, 0, 0, 10),
        };
        group.Controls.Add(content);
        return group;
    }

    private static FlowLayoutPanel Stack(params Control[] children)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
        };
        panel.Controls.AddRange(children);
        return panel;
    }

    private static FlowLayoutPanel Row(params Control[] children)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0, 2, 0, 2),
        };
        panel.Controls.AddRange(children);
        return panel;
    }

    private static Control Indent(Control control)
    {
        control.Margin = new Padding(20, 2, 3, 3);
        return control;
    }
}
