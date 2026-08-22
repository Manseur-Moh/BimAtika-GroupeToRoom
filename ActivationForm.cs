using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace MonPlugin
{
    // =====================================================================
    //  Fenetre affichee quand l'essai gratuit (30 jours) est termine ou
    //  pour informer du nombre de jours restants. Permet de saisir une
    //  cle de licence ou d'ouvrir la page d'achat.
    // =====================================================================
    public class ActivationForm : Form
    {
        // URL de la page d'achat (Gumroad/PayPal/site perso) - a completer.
        public const string PurchaseUrl = "https://bimatika.com/acheter";

        private readonly TextBox _txtName;
        private readonly TextBox _txtKey;
        private readonly Label _lblInfo;

        public bool WasActivated { get; private set; }

        public ActivationForm(int trialDaysLeft)
        {
            Text = "BIMATIKA - Activation";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(420, 260);
            BackColor = Color.FromArgb(17, 24, 39);

            string message = trialDaysLeft >= 0
                ? "Essai gratuit : " + trialDaysLeft + " jour(s) restant(s)."
                : "Votre essai gratuit de " + LicenseManager.TrialDays + " jours est termine.";

            var title = new Label
            {
                Text = "BIMATIKA - Groupe par piece",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Left = 20, Top = 15, Width = 380, Height = 26,
            };
            _lblInfo = new Label
            {
                Text = message + "\nEntrez votre nom/email et votre cle pour activer,\nou achetez une licence (10$, sans abonnement).",
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Segoe UI", 9),
                Left = 20, Top = 45, Width = 380, Height = 60,
            };

            var lblName = new Label { Text = "Nom / email :", ForeColor = Color.FromArgb(148, 163, 184), Left = 20, Top = 112, Width = 110, Height = 22 };
            _txtName = new TextBox { Left = 140, Top = 109, Width = 260 };

            var lblKey = new Label { Text = "Cle de licence :", ForeColor = Color.FromArgb(148, 163, 184), Left = 20, Top = 142, Width = 110, Height = 22 };
            _txtKey = new TextBox { Left = 140, Top = 139, Width = 260 };

            var btnBuy = new Button
            {
                Text = "Acheter (10$) →",
                Left = 20, Top = 180, Width = 180, Height = 34,
                BackColor = Color.FromArgb(51, 65, 85), ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            };
            btnBuy.FlatAppearance.BorderSize = 0;
            btnBuy.Click += (s, e) => { try { Process.Start(new ProcessStartInfo(PurchaseUrl) { UseShellExecute = true }); } catch { } };

            var btnActivate = new Button
            {
                Text = "Activer",
                Left = 220, Top = 180, Width = 180, Height = 34,
                BackColor = Color.FromArgb(29, 78, 216), ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            };
            btnActivate.FlatAppearance.BorderSize = 0;
            btnActivate.Click += OnActivate;

            var btnLater = trialDaysLeft >= 0 ? new Button
            {
                Text = "Continuer l'essai",
                Left = 20, Top = 222, Width = 380, Height = 26,
                BackColor = BackColor, ForeColor = Color.FromArgb(148, 163, 184), FlatStyle = FlatStyle.Flat,
            } : null;
            if (btnLater != null)
            {
                btnLater.FlatAppearance.BorderSize = 0;
                btnLater.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            }

            Controls.Add(title);
            Controls.Add(_lblInfo);
            Controls.Add(lblName);
            Controls.Add(_txtName);
            Controls.Add(lblKey);
            Controls.Add(_txtKey);
            Controls.Add(btnBuy);
            Controls.Add(btnActivate);
            if (btnLater != null) Controls.Add(btnLater);

            AcceptButton = btnActivate;
        }

        private void OnActivate(object sender, EventArgs e)
        {
            if (LicenseManager.TryActivate(_txtName.Text, _txtKey.Text))
            {
                WasActivated = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show(this, "Nom ou cle de licence invalide.", "BIMATIKA",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
