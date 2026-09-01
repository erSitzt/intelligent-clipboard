using System.Drawing;
using IntelligentClipboard.Core;
using IntelligentClipboard.Core.Formatting;

namespace IntelligentClipboard.App.Forms;

/// <summary>Die Abfrage, die zwischen Strg+V und dem eigentlichen Einfügen steht.</summary>
internal sealed class FormatPickerForm : Form
{
    private const int PreviewRows = 8;
    private const int PreviewColumns = 12;
    private const string CustomProfileId = "__custom";

    private readonly TableData _preview;
    private readonly TableData _full;
    private readonly AppSettings _settings;
    private readonly List<RadioButton> _choices = [];
    private readonly TextBox _customDelimiter;
    private readonly TextBox _previewBox;
    private readonly CheckBox _remember;

    public FormatPickerForm(TableData table, AppSettings settings)
    {
        _full = table;
        _preview = table.Truncate(PreviewRows, PreviewColumns);
        _settings = settings;

        Text = "Einfügen als …";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        ClientSize = new Size(560, 520);
        Padding = new Padding(12);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // Kopfzeile
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // Auswahl
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Vorschau
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // Merken
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));   // Schaltflächen

        layout.Controls.Add(CreateHeader(), 0, 0);
        layout.Controls.Add(CreateChoices(out _customDelimiter), 0, 1);

        _previewBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            WordWrap = false,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 9F),
            BackColor = SystemColors.Window,
        };
        var previewGroup = new GroupBox
        {
            Text = "Vorschau",
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
        };
        previewGroup.Controls.Add(_previewBox);
        layout.Controls.Add(previewGroup, 0, 2);

        _remember = new CheckBox
        {
            Text = "Auswahl für diese Kopie merken (nicht erneut fragen)",
            AutoSize = true,
            Checked = settings.AskOncePerCopy,
            Margin = new Padding(3, 8, 3, 4),
        };
        layout.Controls.Add(_remember, 0, 3);
        layout.Controls.Add(CreateButtons(), 0, 4);

        Controls.Add(layout);

        SelectProfile(settings.LastProfileId);
        UpdatePreview();
    }

    public FormatProfile? Result { get; private set; }

    /// <summary>Was der Aufrufer tun soll. Ohne Zutun bleibt es beim Abbruch.</summary>
    public PickerOutcome Outcome { get; private set; } = PickerOutcome.Abgebrochen;

    public bool RememberChoice => _remember.Checked;

    private Control CreateHeader()
    {
        var shape = _full.RowCount == 1 && _full.ColumnCount == 1
            ? "1 Zelle"
            : $"{_full.RowCount} Zeilen × {_full.ColumnCount} Spalten";

        return new Label
        {
            Text = $"Tabellendaten in der Zwischenablage – {shape}. Format wählen (Ziffern 1–9):",
            AutoSize = true,
            Margin = new Padding(3, 0, 3, 8),
        };
    }

    private Control CreateChoices(out TextBox customBox)
    {
        // Alle Auswahlknöpfe müssen im selben Container liegen, sonst bildet Windows Forms
        // getrennte Gruppen und das eigene Trennzeichen ließe sich zusätzlich zu 1–7 anwählen.
        var panel = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var index = 1;
        foreach (var profile in _settings.Profiles)
        {
            var radio = new RadioButton
            {
                Text = $"&{index}   {profile.Label}",
                Tag = profile,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 1, 3, 1),
            };
            radio.CheckedChanged += (_, _) => UpdatePreview();
            _choices.Add(radio);
            panel.Controls.Add(radio, 0, index - 1);
            panel.SetColumnSpan(radio, 2);
            index++;
        }

        var customRadio = new RadioButton
        {
            Text = $"&{index}   Eigenes Trennzeichen:",
            Tag = null,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 4, 3, 1),
        };
        customRadio.CheckedChanged += (_, _) => UpdatePreview();
        _choices.Add(customRadio);
        panel.Controls.Add(customRadio, 0, index - 1);

        customBox = new TextBox
        {
            Text = _settings.CustomDelimiter,
            Width = 90,
            Margin = new Padding(3, 3, 3, 1),
        };
        var box = customBox;
        customBox.TextChanged += (_, _) =>
        {
            if (!customRadio.Checked)
                customRadio.Checked = true;
            else
                UpdatePreview();
        };
        customBox.Enter += (_, _) => customRadio.Checked = true;

        // Eingabefeld und Hinweis füllen die zweite Spalte derselben Zeile – der
        // Auswahlknopf selbst bleibt ein direktes Kind von <c>panel</c>.
        var customInput = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0),
        };
        customInput.Controls.Add(box);
        customInput.Controls.Add(new Label
        {
            Text = "(\\t für Tabulator)",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 7, 3, 1),
        });
        panel.Controls.Add(customInput, 1, index - 1);

        return panel;
    }

    private Control CreateButtons()
    {
        var paste = new Button { Text = "&Einfügen", DialogResult = DialogResult.OK, AutoSize = true, Margin = new Padding(6, 0, 0, 0) };
        var cancel = new Button { Text = "&Abbrechen", DialogResult = DialogResult.Cancel, AutoSize = true, Margin = new Padding(6, 0, 0, 0) };

        paste.Click += (_, _) =>
        {
            Result = BuildSelectedProfile();
            if (Result is not null)
            {
                Outcome = PickerOutcome.Umgewandelt;
                return;
            }

            // Eigenes Trennzeichen gewählt, aber Feld leer: Dialog offen lassen,
            // sonst schlösse er sich, ohne etwas einzufügen.
            DialogResult = DialogResult.None;
            _customDelimiter.Focus();
            _customDelimiter.SelectAll();
        };

        AcceptButton = paste;
        CancelButton = cancel;

        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0, 6, 0, 0),
        };
        panel.Controls.Add(cancel);
        panel.Controls.Add(paste);

        // Esc tut jetzt etwas, statt nur abzubrechen – das muss man sehen können.
        panel.Controls.Add(new Label
        {
            Text = "Esc fügt unverändert ein",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(6, 7, 12, 0),
        });

        return panel;
    }

    private void SelectProfile(string profileId)
    {
        var match = _choices.FirstOrDefault(c => c.Tag is FormatProfile p && p.Id == profileId)
                    ?? _choices.FirstOrDefault(c => c.Tag is FormatProfile p && p.Id == "pipe")
                    ?? _choices[0];
        match.Checked = true;
    }

    private FormatProfile? BuildSelectedProfile()
    {
        var selected = _choices.FirstOrDefault(c => c.Checked);
        if (selected is null)
            return null;

        if (selected.Tag is FormatProfile profile)
            return profile;

        var delimiter = TableFormatter.UnescapeDelimiter(_customDelimiter.Text);
        if (delimiter.Length == 0)
            return null;

        return new FormatProfile
        {
            Id = CustomProfileId,
            Label = $"Eigenes Trennzeichen ({_customDelimiter.Text})",
            Kind = OutputKind.Delimited,
            Delimiter = delimiter,
            Quoting = QuoteMode.NurWennNoetig,
            Newlines = NewlineMode.DurchLeerzeichen,
            JoinSingleColumn = true,
        };
    }

    private void UpdatePreview()
    {
        var profile = BuildSelectedProfile();
        if (profile is null)
        {
            _previewBox.Text = "(kein Trennzeichen angegeben)";
            return;
        }

        try
        {
            var text = TableFormatter.Format(_preview, profile);
            if (_full.RowCount > PreviewRows || _full.ColumnCount > PreviewColumns)
                text += Environment.NewLine + "… (gekürzte Vorschau)";

            _previewBox.Text = text.Replace("\t", "→");
        }
        catch (Exception ex)
        {
            Log.Error("Vorschau fehlgeschlagen", ex);
            _previewBox.Text = "(Vorschau nicht möglich)";
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Zifferntasten wählen direkt – auch wenn der Fokus im Textfeld steht, solange
        // dort nicht getippt wird.
        if (e.KeyCode is >= Keys.D1 and <= Keys.D9 && !_customDelimiter.Focused)
        {
            var index = e.KeyCode - Keys.D1;
            if (index < _choices.Count)
            {
                var choice = _choices[index];
                choice.Checked = true;

                // Beim eigenen Trennzeichen gleich ins Eingabefeld springen,
                // sonst wäre die Auswahl ohne Maus nicht zu Ende zu führen.
                if (choice.Tag is null)
                {
                    _customDelimiter.Focus();
                    _customDelimiter.SelectAll();
                }

                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
        }

        base.OnKeyDown(e);
    }

    /// <summary>
    /// Esc reicht das Original unverändert durch, statt nur abzubrechen: Wer das Fenster
    /// ungefragt vor sich hat, will meist einfach einfügen. Abgebrochen wird weiterhin über
    /// „Abbrechen“ (Alt+A) oder das Schließfeld – dann wird nichts eingefügt.
    /// </summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // ProcessCmdKey läuft vor ProcessDialogKey, wo Esc sonst die CancelButton auslöst.
        if (keyData == Keys.Escape)
        {
            Result = null;
            Outcome = PickerOutcome.Unveraendert;
            DialogResult = DialogResult.OK;
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnLoad(EventArgs e)
    {
        // Vor dem ersten Zeichnen setzen, sonst springt das Fenster sichtbar.
        PositionAtCursor();
        base.OnLoad(e);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        // Das Programm hat keinen Eingabefokus, wenn es aus dem Hook heraus aufgerufen wird.
        ForegroundHelper.Activate(Handle);
        Activate();
        BringToFront();
    }

    private void PositionAtCursor()
    {
        var cursor = Cursor.Position;
        var work = Screen.FromPoint(cursor).WorkingArea;

        var x = Math.Min(Math.Max(cursor.X - Width / 2, work.Left), work.Right - Width);
        var y = Math.Min(Math.Max(cursor.Y - 40, work.Top), work.Bottom - Height);
        Location = new Point(x, y);
    }
}
