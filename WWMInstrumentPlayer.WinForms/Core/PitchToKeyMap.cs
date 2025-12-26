using System.Collections.Generic;

namespace WWMInstrumentPlayer.WinForms;

/// <summary>
/// Pitch → key combo mapping for 3-octave window 48–83.
/// Mirrors the Python mapping (z-row, a-row, q-row).
/// </summary>
public static class PitchToKeyMap
{
    public const int BaseLow = 48;
    public const int BaseMed = BaseLow + 12;
    public const int BaseHigh = BaseLow + 24;

    private static readonly Dictionary<int, string> Map = new()
    {
        // High octave (q–u)
        [BaseHigh + 0] = "q",
        [BaseHigh + 1] = "shift+q",
        [BaseHigh + 2] = "w",
        [BaseHigh + 3] = "ctrl+e",
        [BaseHigh + 4] = "e",
        [BaseHigh + 5] = "r",
        [BaseHigh + 6] = "shift+r",
        [BaseHigh + 7] = "t",
        [BaseHigh + 8] = "shift+t",
        [BaseHigh + 9] = "y",
        [BaseHigh + 10] = "ctrl+u",
        [BaseHigh + 11] = "u",

        // Medium octave (a–j)
        [BaseMed + 0] = "a",
        [BaseMed + 1] = "shift+a",
        [BaseMed + 2] = "s",
        [BaseMed + 3] = "ctrl+d",
        [BaseMed + 4] = "d",
        [BaseMed + 5] = "f",
        [BaseMed + 6] = "shift+f",
        [BaseMed + 7] = "g",
        [BaseMed + 8] = "shift+g",
        [BaseMed + 9] = "h",
        [BaseMed + 10] = "ctrl+j",
        [BaseMed + 11] = "j",

        // Low octave (z–m)
        [BaseLow + 0] = "z",
        [BaseLow + 1] = "shift+z",
        [BaseLow + 2] = "x",
        [BaseLow + 3] = "ctrl+c",
        [BaseLow + 4] = "c",
        [BaseLow + 5] = "v",
        [BaseLow + 6] = "shift+v",
        [BaseLow + 7] = "b",
        [BaseLow + 8] = "shift+b",
        [BaseLow + 9] = "n",
        [BaseLow + 10] = "ctrl+m",
        [BaseLow + 11] = "m",
    };

    public static bool TryGetCombo(int pitch, out KeyCombo? combo)
    {
        combo = null;
        if (!Map.TryGetValue(pitch, out var s)) return false;
        return KeyCombo.TryParse(s, out combo);
    }
}
