using System;
using System.Diagnostics;
using System.Drawing;
using System.Security.Principal;
using System.Windows.Forms;

namespace AutoClickerLite
{
    public class MainForm : Form
    {
        private Config           _config;
        private AutoClickEngine  _engine;
        private HotkeyManager    _hotkeys;

        // Mode toggle
        private Button _btnModeInterval, _btnModeCps;
        private Panel  _panelInterval, _panelCps;
        private NumericUpDown _nudCps;

        // Interval fields (live inside _panelInterval)
        private NumericUpDown _nudDays, _nudHours, _nudMins, _nudSecs, _nudMs;

        // Click options
        private Button _btnMouseLeft, _btnMouseRight, _btnMouseMiddle;
        private Button _btnClickSingle, _btnClickDouble;

        // Repeat
        private RadioButton   _radUntilStopped, _radCount;
        private NumericUpDown _nudRepeatCount;

        // Actions
        private Button _btnStart, _btnStop, _btnHotkeys;
        private Label  _lblStatus;

        private bool _configuringHotkeys;

        // Tray
        private NotifyIcon       _trayIcon;
        private ContextMenuStrip _trayMenu;

        private static readonly Color _startIdleColor   = Color.FromArgb(60, 161, 255);
        private static readonly Color _startActiveColor = Color.FromArgb(18, 108, 195);
        private static readonly Color _optionOnColor    = Color.FromArgb(60, 161, 255);

        private const int M  = 20;   // side margin
        private const int W  = 500;  // client width
        private const int NW = 80;   // interval NUD width

        public MainForm()
        {
            _config  = ConfigManager.Load();
            _engine  = new AutoClickEngine();
            _hotkeys = new HotkeyManager(this);

            BuildUI();
            SetupTray();
            ApplyConfig();
            RegisterHotkeys();

            _engine.Stopped += () => SafeInvoke(OnEngineStopped);
        }

        private void BuildUI()
        {
            Text                = IsElevated() ? "autoclicker.lite  [Administrator]" : "autoclicker.lite";
            ClientSize          = new Size(W, 445);
            FormBorderStyle     = FormBorderStyle.FixedSingle;
            MaximizeBox         = false;
            StartPosition       = FormStartPosition.CenterScreen;
            Font                = new Font("Segoe UI", 9f);
            AutoScaleMode       = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            TopMost             = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            int y = 10;

            // Title
            var title = Lbl("autoclicker.lite", M, y);
            title.Font     = new Font("Segoe UI", 11f, FontStyle.Bold);
            title.AutoSize = true;
            y += 28;

            Sep(y); y += 10;

            // ── INPUT MODE ────────────────────────────────────────────────────
            SecLabel("INPUT MODE", y); y += 18;

            _btnModeInterval = OptionBtn("Interval Mode",      M,   y, 220);
            _btnModeCps      = OptionBtn("Clicks per Second", 260,  y, 220);
            _btnModeInterval.Click += (s, e) => SelectMode("Interval");
            _btnModeCps.Click      += (s, e) => SelectMode("CPS");
            y += 36;

            Sep(y); y += 10;

            // ── DYNAMIC INPUT PANEL ───────────────────────────────────────────
            const int PANEL_H = 52;

            _panelCps = new Panel
            {
                Location = new Point(0, y),
                Size     = new Size(W, PANEL_H),
                Visible  = false
            };
            BuildCpsPanel();
            Controls.Add(_panelCps);

            _panelInterval = new Panel
            {
                Location = new Point(0, y),
                Size     = new Size(W, PANEL_H),
                Visible  = false
            };
            BuildIntervalPanel();
            Controls.Add(_panelInterval);

            y += PANEL_H;

            Sep(y); y += 10;

            // ── CLICK OPTIONS ─────────────────────────────────────────────────
            SecLabel("CLICK OPTIONS", y); y += 18;

            Lbl("Button:", M, y + 5, autoSize: true);
            _btnMouseLeft   = OptionBtn("Left",   72,  y, 68);
            _btnMouseRight  = OptionBtn("Right",  142, y, 68);
            _btnMouseMiddle = OptionBtn("Middle", 212, y, 68);
            _btnMouseLeft.Click   += (s, e) => SelectMouseButton("Left");
            _btnMouseRight.Click  += (s, e) => SelectMouseButton("Right");
            _btnMouseMiddle.Click += (s, e) => SelectMouseButton("Middle");

            Lbl("Type:", 300, y + 5, autoSize: true);
            _btnClickSingle = OptionBtn("Single", 338, y, 70);
            _btnClickDouble = OptionBtn("Double", 410, y, 70);
            _btnClickSingle.Click += (s, e) => SelectClickType("Single");
            _btnClickDouble.Click += (s, e) => SelectClickType("Double");
            y += 36;

            Sep(y); y += 10;

            // ── REPEAT ───────────────────────────────────────────────────────
            SecLabel("REPEAT", y); y += 18;

            _radUntilStopped = new RadioButton
            {
                Text     = "Until stopped",
                Location = new Point(M, y),
                AutoSize = true,
                Checked  = true
            };
            _radUntilStopped.CheckedChanged += (s, e) =>
            {
                if (!_radUntilStopped.Checked) return;
                _config.RepeatMode      = "UntilStopped";
                _nudRepeatCount.Enabled = false;
                ConfigManager.Save(_config);
            };
            Controls.Add(_radUntilStopped);

            _radCount = new RadioButton { Text = "Repeat", Location = new Point(200, y), AutoSize = true };
            _radCount.CheckedChanged += (s, e) =>
            {
                if (!_radCount.Checked) return;
                _config.RepeatMode      = "Count";
                _nudRepeatCount.Enabled = true;
                ConfigManager.Save(_config);
            };
            Controls.Add(_radCount);

            _nudRepeatCount = new NumericUpDown
            {
                Location = new Point(262, y - 2),
                Width    = 80,
                Minimum  = 1,
                Maximum  = 9999999,
                Value    = 10,
                Enabled  = false
            };
            _nudRepeatCount.ValueChanged += (s, e) =>
            { _config.RepeatCount = (int)_nudRepeatCount.Value; ConfigManager.Save(_config); };
            Controls.Add(_nudRepeatCount);
            Lbl("times", 348, y + 4, autoSize: true);
            y += 32;

            Sep(y); y += 10;

            // ── HOTKEYS ──────────────────────────────────────────────────────
            _btnHotkeys = Btn("Hotkeys", M, y, W - 2 * M, 34);
            _btnHotkeys.Click += (s, e) => ShowHotkeysForm();
            y += 44;

            Sep(y); y += 10;

            // ── START / STOP ─────────────────────────────────────────────────
            _btnStart = new Button
            {
                Text      = $"Start ({_config.StartHotkey})",
                Location  = new Point(M, y),
                Size      = new Size(220, 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = _startIdleColor,
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            _btnStart.FlatAppearance.BorderColor        = Color.FromArgb(20, 110, 200);
            _btnStart.FlatAppearance.BorderSize         = 1;
            _btnStart.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 180, 255);
            _btnStart.FlatAppearance.MouseDownBackColor = Color.FromArgb(18, 108, 195);
            _btnStart.Click     += (s, e) => StartClicking();
            _btnStart.MouseDown += (s, e) => { if (e.Button == MouseButtons.Right) PromptHotkey("Start"); };
            Controls.Add(_btnStart);

            _btnStop = Btn($"Stop ({_config.StopHotkey})", 260, y, 220, 48);
            _btnStop.BackColor = Color.FromArgb(200, 45, 45);
            _btnStop.ForeColor = Color.White;
            _btnStop.Font      = new Font("Segoe UI", 10f, FontStyle.Bold);
            _btnStop.Click     += (s, e) => StopClicking();
            _btnStop.MouseDown += (s, e) => { if (e.Button == MouseButtons.Right) PromptHotkey("Stop"); };
            y += 58;

            Sep(y); y += 8;

            _lblStatus = Lbl("Idle", M, y, autoSize: true);
            _lblStatus.ForeColor = Color.Gray;
        }

        private void BuildCpsPanel()
        {
            _nudCps = new NumericUpDown
            {
                Location  = new Point(M, 1),
                Width     = W - 2 * M,
                Minimum   = 1,
                Maximum   = 10000,
                Value     = 10,
                Font      = new Font("Segoe UI", 12f),
                TextAlign = HorizontalAlignment.Center
            };
            _nudCps.ValueChanged += OnCpsChanged;
            _panelCps.Controls.Add(_nudCps);

            _panelCps.Controls.Add(new Label
            {
                Text      = "Clicks per second",
                Location  = new Point(M, 33),
                Width     = W - 2 * M,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray,
                AutoSize  = false,
                Font      = new Font("Segoe UI", 7.5f)
            });
        }

        private void BuildIntervalPanel()
        {
            const int NG = 15;
            _nudDays  = IntervalFieldInPanel(_panelInterval, "Days",  M + 0 * (NW + NG), 999,    0);
            _nudHours = IntervalFieldInPanel(_panelInterval, "Hours", M + 1 * (NW + NG), 59,     0);
            _nudMins  = IntervalFieldInPanel(_panelInterval, "Mins",  M + 2 * (NW + NG), 59,     0);
            _nudSecs  = IntervalFieldInPanel(_panelInterval, "Secs",  M + 3 * (NW + NG), 59,     0);
            _nudMs    = IntervalFieldInPanel(_panelInterval, "Ms",    M + 4 * (NW + NG), 999999, 100);
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private Label Lbl(string text, int x, int y, bool autoSize = false)
        {
            var l = new Label { Text = text, Location = new Point(x, y), AutoSize = autoSize };
            if (!autoSize) l.Width = 100;
            Controls.Add(l);
            return l;
        }

        private void Sep(int y)
        {
            Controls.Add(new Panel
            {
                Location  = new Point(0, y),
                Size      = new Size(W, 1),
                BackColor = Color.Silver
            });
        }

        private void SecLabel(string text, int y)
        {
            Controls.Add(new Label
            {
                Text      = text,
                Location  = new Point(M, y),
                ForeColor = Color.Gray,
                AutoSize  = true,
                Font      = new Font("Segoe UI", 7.5f)
            });
        }

        private NumericUpDown IntervalFieldInPanel(Panel panel, string labelText, int x, decimal max, decimal val)
        {
            var nud = new NumericUpDown
            {
                Location  = new Point(x, 2),
                Width     = NW,
                Minimum   = 0,
                Maximum   = max,
                Value     = val,
                TextAlign = HorizontalAlignment.Center
            };
            nud.ValueChanged += OnIntervalChanged;
            panel.Controls.Add(nud);

            panel.Controls.Add(new Label
            {
                Text      = labelText,
                Location  = new Point(x, 30),
                Width     = NW,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray,
                AutoSize  = false
            });
            return nud;
        }

        private Button OptionBtn(string text, int x, int y, int width)
        {
            var b = new Button
            {
                Text      = text,
                Location  = new Point(x, y),
                Size      = new Size(width, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = SystemColors.Control,
                ForeColor = SystemColors.ControlText,
                Cursor    = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.Silver;
            b.FlatAppearance.BorderSize  = 1;
            Controls.Add(b);
            return b;
        }

        private Button Btn(string text, int x, int y, int width, int height)
        {
            var b = new Button
            {
                Text      = text,
                Location  = new Point(x, y),
                Size      = new Size(width, height),
                FlatStyle = FlatStyle.Standard,
                Cursor    = Cursors.Hand
            };
            Controls.Add(b);
            return b;
        }

        // ── Mode selection ────────────────────────────────────────────────────

        private void SelectMode(string mode)
        {
            _config.InputMode = mode;

            bool cps = mode == "CPS";
            _panelCps.Visible      = cps;
            _panelInterval.Visible = !cps;
            ApplyOptionState(_btnModeCps,      cps);
            ApplyOptionState(_btnModeInterval, !cps);

            if (cps)
                _config.IntervalMs = CpsToMs(_config.CpsValue);
            else
                SyncIntervalFromNuds();

            ConfigManager.Save(_config);
        }

        // ── Option selection ──────────────────────────────────────────────────

        private void SelectMouseButton(string choice)
        {
            _config.MouseButton = choice;
            ConfigManager.Save(_config);
            ApplyOptionState(_btnMouseLeft,   choice == "Left");
            ApplyOptionState(_btnMouseRight,  choice == "Right");
            ApplyOptionState(_btnMouseMiddle, choice == "Middle");
        }

        private void SelectClickType(string choice)
        {
            _config.ClickType = choice;
            ConfigManager.Save(_config);
            ApplyOptionState(_btnClickSingle, choice == "Single");
            ApplyOptionState(_btnClickDouble, choice == "Double");
        }

        private void ApplyOptionState(Button btn, bool on)
        {
            btn.BackColor = on ? _optionOnColor : SystemColors.Control;
            btn.ForeColor = on ? Color.White : SystemColors.ControlText;
            btn.FlatAppearance.BorderColor = on ? Color.FromArgb(20, 110, 200) : Color.Silver;
        }

        // ── Config apply ─────────────────────────────────────────────────────

        private void ApplyConfig()
        {
            // Interval NUDs (always set even if hidden — used when switching mode)
            long rem   = _config.IntervalMs;
            long days  = rem / 86400000; rem %= 86400000;
            long hours = rem / 3600000;  rem %= 3600000;
            long mins  = rem / 60000;    rem %= 60000;
            long secs  = rem / 1000;     rem %= 1000;
            _nudDays.Value  = Math.Min(days,  999);
            _nudHours.Value = Math.Min(hours, 59);
            _nudMins.Value  = Math.Min(mins,  59);
            _nudSecs.Value  = Math.Min(secs,  59);
            _nudMs.Value    = Math.Min(rem,   999999);

            _nudCps.Value = (decimal)Math.Max(1, Math.Min(10000, _config.CpsValue));

            SelectMode(_config.InputMode ?? "CPS");

            SelectMouseButton(_config.MouseButton);
            SelectClickType(_config.ClickType);

            if (_config.RepeatMode == "Count")
            {
                _radCount.Checked       = true;
                _nudRepeatCount.Value   = Math.Max(1, _config.RepeatCount);
                _nudRepeatCount.Enabled = true;
            }

            _btnStart.Text = $"Start ({_config.StartHotkey})";
            _btnStop.Text  = $"Stop ({_config.StopHotkey})";
        }

        private void RegisterHotkeys()
        {
            if (_configuringHotkeys) return;

            _hotkeys.Unregister("Start");
            _hotkeys.Unregister("Stop");
            _hotkeys.Unregister("StartStop");

            if (_config.StartHotkey == _config.StopHotkey)
            {
                if (Enum.TryParse(_config.StartHotkey, out Keys k))
                    _hotkeys.Register("StartStop", k, ToggleClicking);
            }
            else
            {
                if (Enum.TryParse(_config.StartHotkey, out Keys sk)) _hotkeys.Register("Start", sk, StartClicking);
                if (Enum.TryParse(_config.StopHotkey,  out Keys ek)) _hotkeys.Register("Stop",  ek, StopClicking);
            }
        }

        // ── Event handlers ───────────────────────────────────────────────────

        private void OnIntervalChanged(object s, EventArgs e) => SyncIntervalFromNuds();

        private void SyncIntervalFromNuds()
        {
            _config.IntervalMs = ((long)_nudDays.Value  * 86400000)
                               + ((long)_nudHours.Value * 3600000)
                               + ((long)_nudMins.Value  * 60000)
                               + ((long)_nudSecs.Value  * 1000)
                               + (long)_nudMs.Value;
            ConfigManager.Save(_config);
        }

        private void OnCpsChanged(object s, EventArgs e)
        {
            _config.CpsValue   = (double)_nudCps.Value;
            _config.IntervalMs = CpsToMs(_config.CpsValue);
            ConfigManager.Save(_config);
        }

        private static long CpsToMs(double cps)
        {
            if (cps <= 0) return 1;
            return Math.Max(1, (long)Math.Round(1000.0 / cps));
        }

        private void StartClicking()
        {
            if (_engine.IsRunning) return;
            _engine.Start(_config);
            _lblStatus.Text      = "Running...";
            _lblStatus.ForeColor = Color.Green;
            SetStartButtonPressed(true);
            if (_trayIcon != null) _trayIcon.Text = "autoclicker.lite — Running";
        }

        private void StopClicking()
        {
            _engine.Stop();
            OnEngineStopped();
        }

        private void ToggleClicking()
        {
            if (_engine.IsRunning) StopClicking();
            else StartClicking();
        }

        private void OnEngineStopped()
        {
            _lblStatus.Text      = "Idle";
            _lblStatus.ForeColor = Color.Gray;
            SetStartButtonPressed(false);
            if (_trayIcon != null) _trayIcon.Text = "autoclicker.lite — Idle";
        }

        private void SetStartButtonPressed(bool pressed)
        {
            if (pressed)
            {
                _btnStart.BackColor = _startActiveColor;
                _btnStart.Padding   = new Padding(3, 3, 0, 0);
                _btnStart.FlatAppearance.BorderColor        = Color.FromArgb(10, 70, 145);
                _btnStart.FlatAppearance.BorderSize         = 2;
                _btnStart.FlatAppearance.MouseOverBackColor = Color.FromArgb(10, 90, 165);
            }
            else
            {
                _btnStart.BackColor = _startIdleColor;
                _btnStart.Padding   = new Padding(0);
                _btnStart.FlatAppearance.BorderColor        = Color.FromArgb(20, 110, 200);
                _btnStart.FlatAppearance.BorderSize         = 1;
                _btnStart.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 180, 255);
            }
        }

        private void PromptHotkey(string name)
        {
            SuspendHotkeys();
            using (var dlg = new Form())
            {
                dlg.Text            = "Set Hotkey";
                dlg.Size            = new Size(260, 100);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition   = FormStartPosition.CenterParent;
                dlg.MaximizeBox     = false;
                dlg.MinimizeBox     = false;
                dlg.KeyPreview      = true;
                dlg.Controls.Add(new Label
                {
                    Text      = $"Press any key for {name}...",
                    Dock      = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font      = new Font("Segoe UI", 9f)
                });
                dlg.KeyDown += (s, e) =>
                {
                    e.Handled = true;
                    AssignHotkey(name, e.KeyCode);
                    dlg.Close();
                };
                dlg.ShowDialog(this);
            }
            ResumeHotkeys();
        }

        private void AssignHotkey(string name, Keys key)
        {
            if (name == "Start")
            {
                _config.StartHotkey = key.ToString();
                _btnStart.Text      = $"Start ({key})";
            }
            else
            {
                _config.StopHotkey = key.ToString();
                _btnStop.Text      = $"Stop ({key})";
            }
            ConfigManager.Save(_config);
            RegisterHotkeys();
        }

        private void ShowHotkeysForm()
        {
            SuspendHotkeys();
            using (var f = new HotkeysForm(_config, AssignHotkey))
                f.ShowDialog(this);
            _btnStart.Text = $"Start ({_config.StartHotkey})";
            _btnStop.Text  = $"Stop ({_config.StopHotkey})";
            ResumeHotkeys();
        }

        private void SuspendHotkeys()
        {
            _configuringHotkeys = true;
            _hotkeys.Unregister("Start");
            _hotkeys.Unregister("Stop");
            _hotkeys.Unregister("StartStop");
        }

        private void ResumeHotkeys()
        {
            _configuringHotkeys = false;
            RegisterHotkeys();
        }

        // ── Tray ─────────────────────────────────────────────────────────────

        private void SetupTray()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Items.Add("Restore", null, (s, e) => RestoreWindow());
            _trayMenu.Items.Add("Start",   null, (s, e) => StartClicking());
            _trayMenu.Items.Add("Stop",    null, (s, e) => StopClicking());
            _trayMenu.Items.Add(new ToolStripSeparator());
            if (!IsElevated())
            {
                _trayMenu.Items.Add("Restart as Administrator", null, (s, e) => RestartAsAdmin());
                _trayMenu.Items.Add(new ToolStripSeparator());
            }
            _trayMenu.Items.Add("Exit", null, (s, e) => ExitApp());

            Icon trayIco = null;
            try { trayIco = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Always visible so the user can always find and restore the app.
            _trayIcon = new NotifyIcon
            {
                Icon             = trayIco ?? SystemIcons.Application,
                ContextMenuStrip = _trayMenu,
                Visible          = true,
                Text             = "autoclicker.lite — Idle"
            };
            _trayIcon.DoubleClick += (s, e) => RestoreWindow();
        }

        private void RestoreWindow()
        {
            if (!Visible) Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private static bool IsElevated()
        {
            using (var id = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        private void RestartAsAdmin()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName        = Application.ExecutablePath,
                    UseShellExecute = true,
                    Verb            = "runas"
                });
                ExitApp();
            }
            catch { }
        }

        private void ExitApp()
        {
            _engine.Stop();
            _hotkeys.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            Application.Exit();
        }

        // ── Overrides ────────────────────────────────────────────────────────

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Hide the tray icon immediately so it doesn't linger after exit.
            if (_trayIcon != null) _trayIcon.Visible = false;
            _engine.Stop();
            base.OnFormClosing(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
                _hotkeys.ProcessMessage(m.WParam.ToInt32());
            base.WndProc(ref m);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _engine.Stop();
                _hotkeys.Dispose();
                _trayIcon?.Dispose();
                _trayMenu?.Dispose();
            }
            base.Dispose(disposing);
        }

        // ── Utility ──────────────────────────────────────────────────────────

        private void SafeInvoke(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired) Invoke(action);
            else action();
        }
    }
}
