using System;
using System.Drawing;
using System.Windows.Forms;

namespace BimatikaInstaller
{
    internal class InstallerForm : Form
    {
        private readonly CheckBox[] _yearBoxes;
        private readonly TextBox _log;
        private readonly Button _installBtn;
        private readonly Button _uninstallBtn;

        public InstallerForm()
        {
            Text            = "BIMATIKA — Installation du plugin Revit";
            Width           = 460;
            Height          = 480;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            MaximizeBox     = false;
            MinimizeBox     = false;
            StartPosition   = FormStartPosition.CenterScreen;
            BackColor       = Color.FromArgb(11, 15, 23);

            var title = new Label
            {
                Text = "BIMATIKA · Groupe par pièce", ForeColor = Color.FromArgb(236, 233, 226),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Left = 24, Top = 20, Width = 400, Height = 28,
            };
            var sub = new Label
            {
                Text = "Sélectionnez les versions de Revit à installer.",
                ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 9),
                Left = 24, Top = 52, Width = 400, Height = 18,
            };

            Controls.Add(title);
            Controls.Add(sub);

            _yearBoxes = new CheckBox[InstallLogic.SupportedYears.Length];
            int top = 84;
            for (int i = 0; i < InstallLogic.SupportedYears.Length; i++)
            {
                int year = InstallLogic.SupportedYears[i];
                bool available = InstallLogic.HasPayload(year);
                bool detected  = InstallLogic.IsRevitInstalled(year);

                var cb = new CheckBox
                {
                    Text      = available
                        ? $"Revit {year}" + (detected ? "  (détecté sur ce poste)" : "")
                        : $"Revit {year}  (build non fournie dans cet installeur)",
                    ForeColor = available ? Color.FromArgb(226, 232, 240) : Color.FromArgb(100, 116, 139),
                    BackColor = BackColor,
                    FlatStyle = FlatStyle.Flat,
                    Font      = new Font("Segoe UI", 10),
                    Left = 24, Top = top, Width = 400, Height = 24,
                    Checked   = available && detected,
                    Enabled   = available,
                };
                cb.FlatAppearance.BorderColor      = Color.FromArgb(100, 116, 139);
                cb.FlatAppearance.CheckedBackColor = Color.FromArgb(29, 78, 216);
                _yearBoxes[i] = cb;
                Controls.Add(cb);
                top += 27;
            }

            _installBtn = new Button
            {
                Text = "Installer →", BackColor = Color.FromArgb(29, 78, 216), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Left = 24, Top = top + 10, Width = 195, Height = 38, Cursor = Cursors.Hand,
            };
            _installBtn.FlatAppearance.BorderSize = 0;
            _installBtn.Click += (s, e) => RunAction(uninstall: false);

            _uninstallBtn = new Button
            {
                Text = "Désinstaller", BackColor = Color.FromArgb(51, 65, 85), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10),
                Left = 229, Top = top + 10, Width = 195, Height = 38, Cursor = Cursors.Hand,
            };
            _uninstallBtn.FlatAppearance.BorderSize = 0;
            _uninstallBtn.Click += (s, e) => RunAction(uninstall: true);

            Controls.Add(_installBtn);
            Controls.Add(_uninstallBtn);

            _log = new TextBox
            {
                Left = 24, Top = top + 58, Width = 400, Height = 90,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(6, 9, 15), ForeColor = Color.FromArgb(148, 163, 184),
                BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 9),
            };
            Controls.Add(_log);

            var closeBtn = new Button
            {
                Text = "Fermer", BackColor = Color.FromArgb(11, 15, 23), ForeColor = Color.FromArgb(148, 163, 184),
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9),
                Left = 24, Top = top + 158, Width = 400, Height = 30, Cursor = Cursors.Hand,
            };
            closeBtn.FlatAppearance.BorderSize = 1;
            closeBtn.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            closeBtn.Click += (s, e) => Close();
            Controls.Add(closeBtn);

            Height = top + 250;
        }

        private void RunAction(bool uninstall)
        {
            var selected = new System.Collections.Generic.List<int>();
            for (int i = 0; i < _yearBoxes.Length; i++)
                if (_yearBoxes[i].Checked) selected.Add(InstallLogic.SupportedYears[i]);

            if (selected.Count == 0)
            {
                _log.Text = "Sélectionnez au moins une version de Revit.";
                return;
            }

            _installBtn.Enabled = false;
            _uninstallBtn.Enabled = false;
            _log.Text = uninstall ? "Désinstallation en cours…\r\n" : "Installation en cours…\r\n";
            Application.DoEvents();

            var results = uninstall ? InstallLogic.UninstallMany(selected) : InstallLogic.InstallMany(selected);
            _log.Clear();
            foreach (var (year, ok, message) in results)
                _log.AppendText((ok ? "✓ " : "✗ ") + message + "\r\n");

            _log.AppendText("\r\nRedémarrez Revit pour que les changements prennent effet.");

            _installBtn.Enabled = true;
            _uninstallBtn.Enabled = true;
        }
    }
}
