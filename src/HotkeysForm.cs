using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AutoClickerLite
{
    public class HotkeysForm : Form
    {
        private readonly Config _config;
        private readonly Action<string, Keys> _onAssign;

        public HotkeysForm(Config config, Action<string, Keys> onAssign)
        {
            _config   = config;
            _onAssign = onAssign;
            BuildUI();
        }

        private void BuildUI()
        {
            Text            = "Hotkeys";
            Size            = new Size(340, 160);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition   = FormStartPosition.CenterParent;
            MaximizeBox     = false;
            MinimizeBox     = false;
            Font            = new Font("Segoe UI", 9f);

            var rows = new List<(string name, string currentKey)>
            {
                ("Start", _config.StartHotkey),
                ("Stop",  _config.StopHotkey),
            };

            int y = 20;
            foreach (var row in rows)
            {
                string name = row.name;

                var nameLabel = new Label
                {
                    Text     = name + ":",
                    Location = new Point(20, y + 4),
                    Width    = 60
                };

                var keyLabel = new Label
                {
                    Text      = row.currentKey,
                    Location  = new Point(90, y + 4),
                    Width     = 120,
                    ForeColor = Color.DimGray
                };

                var changeBtn = new Button
                {
                    Text      = "Change",
                    Location  = new Point(220, y),
                    Size      = new Size(80, 28),
                    FlatStyle = FlatStyle.Standard,
                    Cursor    = Cursors.Hand
                };

                changeBtn.Click += (s, e) =>
                {
                    Keys captured = CaptureKey(name);
                    if (captured == Keys.None) return;
                    keyLabel.Text = captured.ToString();
                    _onAssign(name, captured);
                };

                Controls.Add(nameLabel);
                Controls.Add(keyLabel);
                Controls.Add(changeBtn);
                y += 44;
            }
        }

        private Keys CaptureKey(string buttonName)
        {
            Keys result = Keys.None;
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
                    Text      = $"Press any key for {buttonName}...",
                    Dock      = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font      = new Font("Segoe UI", 9f)
                });

                dlg.KeyDown += (s, e) =>
                {
                    e.Handled = true;
                    result = e.KeyCode;
                    dlg.Close();
                };

                dlg.ShowDialog(this);
            }
            return result;
        }
    }
}
