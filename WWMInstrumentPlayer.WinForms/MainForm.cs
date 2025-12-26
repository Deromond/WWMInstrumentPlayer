using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WWMInstrumentPlayer.WinForms;

public sealed class MainForm : Form
{
    private const int HOTKEY_ID = 0xB00B;
    private const uint MOD_ALT = 0x0001;
    private const uint MOD_CONTROL = 0x0002;
    private const uint VK_F11 = 0x7A;

    private readonly ListBox _playlist = new();
    private readonly Button _btnAdd = new();
    private readonly Button _btnRemove = new();
    private readonly Button _btnPlay = new();
    private readonly Button _btnPlayFromHere = new();
    private readonly Button _btnStop = new();
    private readonly Button _btnFocusGame = new();
    private readonly NumericUpDown _numHoldMs = new();
    private ToolStripStatusLabel? _status;

    private CancellationTokenSource? _cts;
    private Task? _playTask;

    private static string PlaylistFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WWMInstrumentPlayer", "playlist.json");

    public MainForm()
    {
        Text = "WWM Instrument Player";
        StartPosition = FormStartPosition.CenterScreen;

        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 12F);

        Width = 1000;
        Height = 650;
        MinimumSize = new Size(920, 600);

        ApplyBackground();
        BuildUi();
        LoadPlaylistFromDisk();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterHotKey(Handle, HOTKEY_ID, MOD_CONTROL | MOD_ALT, VK_F11);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_HOTKEY = 0x0312;
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
        {
            StopPlayback("Stopped.");
            return;
        }
        base.WndProc(ref m);
    }

    private void ApplyBackground()
    {
        try
        {
            var img = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "background.png");
            if (File.Exists(img))
            {
                BackgroundImage = Image.FromFile(img);
                BackgroundImageLayout = ImageLayout.Stretch;
            }
        }
        catch { }
    }

    private void BuildUi()
    {
        var title = new Label
        {
            Dock = DockStyle.Top,
            Height = 52,
            Text = "WHERE WINDS MEET • Instrument Player",
            Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(110, 0, 0, 0),
            Padding = new Padding(14, 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var actionBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 72,
            BackColor = Color.FromArgb(140, 0, 0, 0)
        };

        var left = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(12, 10, 0, 0),
            BackColor = Color.Transparent,
            WrapContents = false
        };

        _btnAdd.Text = "Add MIDI…";
        StyleButton(_btnAdd);
        _btnAdd.Click += (_, _) => AddMidi();

        _btnRemove.Text = "Remove";
        StyleButton(_btnRemove);
        _btnRemove.Click += (_, _) => RemoveSelected();

        left.Controls.Add(_btnAdd);
        left.Controls.Add(_btnRemove);

        var right = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 12, 0),
            BackColor = Color.Transparent,
            WrapContents = false
        };

        _btnStop.Text = "Stop (Ctrl+Alt+F11)";
        StyleButton(_btnStop, danger: true);
        _btnStop.Enabled = false;
        _btnStop.Click += (_, _) => StopPlayback("Stopped.");

        _btnPlayFromHere.Text = "Play From Selected";
        StyleButton(_btnPlayFromHere);
        _btnPlayFromHere.Click += async (_, _) => await PlayFromSelectedAsync();

        _btnPlay.Text = "Play";
        StyleButton(_btnPlay, primary: true);
        _btnPlay.Click += async (_, _) => await PlaySingleAsync();

        right.Controls.AddRange(new Control[] { _btnStop, _btnPlayFromHere, _btnPlay });

        actionBar.Controls.Add(left);
        actionBar.Controls.Add(right);

        var playlistPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            BackColor = Color.FromArgb(200, 255, 255, 255)
        };

        _playlist.Dock = DockStyle.Fill;
        _playlist.Font = new Font("Segoe UI", 11F);
        _playlist.IntegralHeight = false;
        _playlist.SelectedIndexChanged += (_, _) => UpdateButtons();

        playlistPanel.Controls.Add(_playlist);

        var bottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 72,
            BackColor = Color.FromArgb(140, 0, 0, 0)
        };

        _btnFocusGame.Text = "Focus Game";
        StyleButton(_btnFocusGame);
        _btnFocusGame.Left = 14;
        _btnFocusGame.Top = 14;
        _btnFocusGame.Click += (_, _) => FocusGame();

        _numHoldMs.Minimum = 0;
        _numHoldMs.Maximum = 50;
        _numHoldMs.Value = 8;
        _numHoldMs.Left = 220;
        _numHoldMs.Top = 18;
        _numHoldMs.Width = 70;

        bottom.Controls.Add(_btnFocusGame);
        bottom.Controls.Add(_numHoldMs);

        var statusStrip = new StatusStrip
        {
            Dock = DockStyle.Bottom,
            SizingGrip = false,
            BackColor = Color.FromArgb(120, 0, 0, 0)
        };
        _status = new ToolStripStatusLabel { ForeColor = Color.White, Spring = true };
        statusStrip.Items.Add(_status);

        Controls.Add(playlistPanel);
        Controls.Add(bottom);
        Controls.Add(actionBar);
        Controls.Add(title);
        Controls.Add(statusStrip);

        SetStatus("Ready. Add MIDI files.");
        UpdateButtons();
    }

    private void StyleButton(Button b, bool primary=false, bool danger=false)
    {
        b.AutoSize = true;
        b.Padding = new Padding(14, 8, 14, 8);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.ForeColor = Color.White;
        b.BackColor = danger
            ? Color.FromArgb(200, 210, 60, 60)
            : primary ? Color.FromArgb(210, 70, 170, 255) : Color.FromArgb(180, 80, 80, 80);
    }

    private void SetStatus(string s)
    {
        if (_status != null) _status.Text = s;
    }

    private void UpdateButtons()
    {
        bool hasSel = _playlist.SelectedIndex >= 0;
        _btnRemove.Enabled = hasSel;
        _btnPlay.Enabled = hasSel;
        _btnPlayFromHere.Enabled = hasSel;
        _btnStop.Enabled = _cts != null;
    }

    private void AddMidi()
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "MIDI files (*.mid;*.midi)|*.mid;*.midi",
            Multiselect = true
        };

        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        foreach (var p in ofd.FileNames)
            if (!_playlist.Items.Contains(p))
                _playlist.Items.Add(p);

        if (_playlist.SelectedIndex < 0 && _playlist.Items.Count > 0)
            _playlist.SelectedIndex = 0;

        SavePlaylistToDisk();
        UpdateButtons();
        SetStatus($"Added {ofd.FileNames.Length} file(s).");
    }

    private void RemoveSelected()
    {
        if (_playlist.SelectedIndex < 0) return;
        _playlist.Items.RemoveAt(_playlist.SelectedIndex);
        SavePlaylistToDisk();
        UpdateButtons();
        SetStatus("Removed.");
    }

    private async Task PlaySingleAsync()
    {
        if (_playlist.SelectedIndex < 0) return;
        await StartPlaybackAsync(new[] { _playlist.SelectedItem!.ToString()! });
    }

    private async Task PlayFromSelectedAsync()
    {
        if (_playlist.SelectedIndex < 0) return;
        var list = _playlist.Items.Cast<object>().Select(x => x.ToString()!).ToArray();
        await StartPlaybackAsync(list.Skip(_playlist.SelectedIndex).ToArray());
    }

    private void FocusGame()
    {
        var h = GameWindow.Find();
        if (h != IntPtr.Zero)
            GameWindow.Focus(h);
    }

    private async Task StartPlaybackAsync(string[] paths)
    {
        if (_cts != null) return;

        FocusGame();
        await Task.Delay(120);

        _cts = new CancellationTokenSource();
        UpdateButtons();
        SetStatus("Playing…");

        var hold = (int)_numHoldMs.Value;
        var ct = _cts.Token;

        _playTask = Task.Run(async () =>
        {
            try
            {
                foreach (var p in paths)
                {
                    ct.ThrowIfCancellationRequested();
                    var macro = MidiMacroBuilder.Build(p);
                    var player = new MacroPlayer(macro, hold);
                    await player.PlayAsync(ct);
                }
            }
            catch { }
            finally
            {
                BeginInvoke(new Action(() =>
                {
                    _cts = null;
                    _playTask = null;
                    UpdateButtons();
                    SetStatus("Ready.");
                }));
            }
        });
    }

    private void StopPlayback(string status)
    {
        try { _cts?.Cancel(); } catch { }
        SetStatus(status);
        UpdateButtons();
    }

    private void LoadPlaylistFromDisk()
    {
        try
        {
            if (!File.Exists(PlaylistFilePath)) return;
            var items = System.Text.Json.JsonSerializer.Deserialize<List<string>>(File.ReadAllText(PlaylistFilePath))!;
            _playlist.Items.Clear();
            foreach (var p in items.Where(File.Exists))
                _playlist.Items.Add(p);

            if (_playlist.SelectedIndex < 0 && _playlist.Items.Count > 0)
                _playlist.SelectedIndex = 0;

            UpdateButtons();
        }
        catch { }
    }

    private void SavePlaylistToDisk()
    {
        try
        {
            var dir = Path.GetDirectoryName(PlaylistFilePath)!;
            Directory.CreateDirectory(dir);
            var items = _playlist.Items.Cast<object>().Select(x => x.ToString()).ToList();
            File.WriteAllText(PlaylistFilePath,
                System.Text.Json.JsonSerializer.Serialize(items, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
