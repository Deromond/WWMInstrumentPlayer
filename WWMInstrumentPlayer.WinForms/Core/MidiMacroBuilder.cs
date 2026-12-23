using System;
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;

namespace WWMInstrumentPlayer.WinForms;

public static class MidiMacroBuilder
{
    public const int WindowMin = 48;
    public const int WindowMax = 83;

    // Chord rolling (same defaults as your Python)
    public const double ChordWindowSeconds = 0.02; // 20 ms
    public const double ChordRollStepSeconds = 0.005; // 5 ms

    public static IReadOnlyList<MacroEvent> Build(string midiPath)
    {
        var midi = MidiFile.Read(midiPath);

        // Collect all note-on events as (timeSeconds, pitch)
        var tempoMap = midi.GetTempoMap();

        // Notes() returns notes with Time/Length in ticks. Convert to metric.
        var notes = midi.GetNotes().Where(n => (int)n.Channel != 9)
                        .Select(n =>
                        {
                            var metric = TimeConverter.ConvertTo<MetricTimeSpan>(n.Time, tempoMap);
                            var seconds = metric.TotalMicroseconds / 1_000_000.0;
                            return new { TimeSeconds = seconds, Pitch = (int)n.NoteNumber };
                        })
                        .ToList();

        if (notes.Count == 0) return Array.Empty<MacroEvent>();

        // Prefer the smallest whole-octave shift that fits the piece.
        int low = notes.Min(n => n.Pitch), high = notes.Max(n => n.Pitch);
        int offset = Enumerable.Range(-7, 15).Select(i => i * 12)
            .OrderBy(i => Math.Max(0, WindowMin-low-i) + Math.Max(0, high+i-WindowMax))
            .ThenBy(i => Math.Abs(i)).First();

        var macro = new List<MacroEvent>(notes.Count);

        foreach (var n in notes)
        {
            int newPitch = n.Pitch + offset;
            while (newPitch < WindowMin) newPitch += 12;
            while (newPitch > WindowMax) newPitch -= 12;

            if (!PitchToKeyMap.TryGetCombo(newPitch, out var combo) || combo is null)
                continue;

            macro.Add(new MacroEvent(n.TimeSeconds, combo, newPitch));
        }

        macro = macro.DistinctBy(e => (e.TimeSeconds, e.Pitch)).OrderBy(e => e.TimeSeconds).ToList();

        // Roll chords for monophonic instrument
        RollChordsInPlace(macro);

        return macro;
    }

    private static void RollChordsInPlace(List<MacroEvent> macro)
    {
        int i = 0;
        while (i < macro.Count)
        {
            double start = macro[i].TimeSeconds;
            int j = i + 1;

            while (j < macro.Count && (macro[j].TimeSeconds - start) <= ChordWindowSeconds)
                j++;

            int size = j - i;
            if (size > 1)
            {
                // Stagger by fixed step, preserving order
                for (int k = i; k < j; k++)
                {
                    double step = j == macro.Count ? ChordRollStepSeconds :
                        Math.Min(ChordRollStepSeconds, (macro[j].TimeSeconds - start) / size);
                    double t = start + (k - i) * step;
                    macro[k] = macro[k] with { TimeSeconds = t };
                }
            }

            i = j;
        }
    }
}
