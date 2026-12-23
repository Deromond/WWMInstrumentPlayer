using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace WWMInstrumentPlayer.WinForms;

internal sealed class MacroPlayer
{
    private readonly IReadOnlyList<MacroEvent> _macro;
    private readonly int _holdMs;

    public MacroPlayer(IReadOnlyList<MacroEvent> macro, int holdMs)
    {
        _macro = macro;
        _holdMs = Math.Max(0, holdMs);
    }

    public async Task PlayAsync(IntPtr window, CancellationToken ct)
    {
        if (_macro.Count == 0) return;

        var sw = Stopwatch.StartNew();

        foreach (var ev in _macro)
        {
            ct.ThrowIfCancellationRequested();

            double targetMs = ev.TimeSeconds * 1000.0;

            // Wait until target time, responsive to cancellation
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                var nowMs = sw.Elapsed.TotalMilliseconds;
                var remaining = targetMs - nowMs;

                if (remaining <= 0) break;

                // keep it responsive
                if (remaining > 10)
                    await Task.Delay((int)Math.Floor(remaining - 5), ct);
                else
                    await Task.Delay(1, ct);
            }

            ct.ThrowIfCancellationRequested();
            KeyInjection.Tap(window, ev.Combo, _holdMs);
        }
    }
}
