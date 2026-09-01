namespace IntelligentClipboard.App;

/// <summary>Was nach dem Auswahlfenster geschehen soll.</summary>
internal enum PickerOutcome
{
    /// <summary>Im gewählten Format einfügen.</summary>
    Umgewandelt,

    /// <summary>Das Original unverändert durchreichen – Esc.</summary>
    Unveraendert,

    /// <summary>Nichts einfügen.</summary>
    Abgebrochen,
}
