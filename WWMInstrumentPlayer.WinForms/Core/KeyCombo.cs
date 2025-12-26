using System.Collections.Generic;
using System.Linq;

namespace WWMInstrumentPlayer.WinForms;

public sealed class KeyCombo
{
    public bool Ctrl { get; }
    public bool Shift { get; }
    public bool Alt { get; } // not used by default mapping, but supported
    public string Key { get; } // single key like "q", "a", "z"

    public KeyCombo(bool ctrl, bool shift, bool alt, string key)
    {
        Ctrl = ctrl;
        Shift = shift;
        Alt = alt;
        Key = key.ToLowerInvariant();
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Ctrl) parts.Add("ctrl");
        if (Shift) parts.Add("shift");
        if (Alt) parts.Add("alt");
        parts.Add(Key);
        return string.Join("+", parts);
    }

    public static bool TryParse(string combo, out KeyCombo? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(combo)) return false;

        var parts = combo.Split('+')
                         .Select(p => p.Trim().ToLowerInvariant())
                         .Where(p => p.Length > 0)
                         .ToArray();

        bool ctrl = false, shift = false, alt = false;
        string? key = null;

        foreach (var p in parts)
        {
            if (p == "ctrl" || p == "control") ctrl = true;
            else if (p == "shift") shift = true;
            else if (p == "alt") alt = true;
            else key = p;
        }

        if (string.IsNullOrWhiteSpace(key)) return false;
        if (key.Length != 1 || key[0] < 'a' || key[0] > 'z') return false;

        result = new KeyCombo(ctrl, shift, alt, key);
        return true;
    }
}
