WWM Instrument Player (.NET WinForms)

What it does
- Loads MIDI files
- Converts notes into in-game keystrokes for Where Winds Meet instruments
- Auto-transposes into 3-octave playable range (48–83)
- Rolls chords (20ms window, 5ms step) so monophonic instruments can play them
- Auto-focuses the game window titled "Where Winds Meet" when you press Play
- Global F11 panic stop

How to run
1) Open the solution in Visual Studio 2022+
2) Restore NuGet packages (Melanchall.DryWetMIDI)
3) Build + Run
4) Add MIDI files, select one, press Play
5) If keystrokes don't register in-game, run Visual Studio / the app as Administrator.
   You can also change app.manifest requestedExecutionLevel to "requireAdministrator".

Notes
- Input is sent via Win32 SendInput. This works best when the game window is focused.
- "Background play" without focusing is intentionally not implemented because many games ignore message-based input.


Debug / Notepad test mode
- Enable 'Debug to Notepad' then press Play.
- You have N seconds to click into Notepad; the app will type visible macro events like [t=0.123 p=72 key=shift+q].

Game mode tips
- This build uses SCANCODE SendInput and runs as Administrator by default (app.manifest).
- If the game still ignores input, increase 'Hold (ms)' (e.g., 10–20ms) and ensure the instrument UI is focused in-game.
