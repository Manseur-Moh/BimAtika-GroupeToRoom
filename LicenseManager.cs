using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace MonPlugin
{
    // =====================================================================
    //  Essai gratuit (30 jours) + activation par cle de licence.
    //  100% hors-ligne : rien n'est envoye sur internet, tout est stocke
    //  dans le registre de l'utilisateur courant (HKCU). Le paiement (10$)
    //  et l'envoi de la cle au client sont geres manuellement en dehors
    //  du plugin (ex: Gumroad/PayPal -> email avec la cle).
    // =====================================================================
    public static class LicenseManager
    {
        public const int TrialDays = 30;

        // Secret utilise pour generer/verifier les cles. C'est une protection
        // dissuasive (pas incassable) : suffisante pour un outil a 10$.
        // A CHANGER avant la premiere diffusion publique du plugin.
        private const string LicenseSecret = "BIMATIKA-GROUPEBYROOM-2026-CHANGE-MOI";

        private const string RegPath = @"Software\BIMATIKA\GroupeByRoom";

        // --- Etat ---

        public static bool IsLicensed()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegPath))
            {
                if (key == null) return false;
                string name = key.GetValue("LicenseName") as string;
                string lic = key.GetValue("LicenseKey") as string;
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(lic)) return false;
                return string.Equals(ComputeKey(name), lic.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }

        // Jours d'essai restants (negatif si expire). Demarre l'essai au tout
        // premier appel en ecrivant la date du jour dans le registre.
        public static int GetTrialDaysLeft()
        {
            DateTime start = EnsureTrialStarted();
            int elapsed = (int)(DateTime.UtcNow.Date - start.Date).TotalDays;
            return TrialDays - elapsed;
        }

        public static bool IsTrialActive()
        {
            return GetTrialDaysLeft() >= 0;
        }

        // Le plugin peut s'executer : soit licencie, soit encore en periode d'essai.
        public static bool CanRun()
        {
            return IsLicensed() || IsTrialActive();
        }

        // --- Activation ---

        public static bool TryActivate(string name, string enteredKey)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(enteredKey)) return false;
            string expected = ComputeKey(name);
            if (!string.Equals(expected, NormalizeKey(enteredKey), StringComparison.OrdinalIgnoreCase))
                return false;

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegPath))
            {
                key.SetValue("LicenseName", name.Trim());
                key.SetValue("LicenseKey", expected);
            }
            return true;
        }

        // Calcule la cle attendue pour un nom/email donne. Le meme calcul doit
        // etre reproduit cote vendeur (voir tools/generate-license-key.ps1)
        // pour fabriquer la cle a envoyer a un client apres paiement.
        public static string ComputeKey(string name)
        {
            string normalized = (name ?? "").Trim().ToUpperInvariant();
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(LicenseSecret)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(normalized));
                string hex = BitConverter.ToString(hash).Replace("-", "").Substring(0, 16).ToUpperInvariant();
                return string.Join("-",
                    hex.Substring(0, 4), hex.Substring(4, 4), hex.Substring(8, 4), hex.Substring(12, 4));
            }
        }

        private static string NormalizeKey(string k)
        {
            return (k ?? "").Trim().ToUpperInvariant().Replace(" ", "");
        }

        private static DateTime EnsureTrialStarted()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegPath))
            {
                string stored = key.GetValue("TrialStart") as string;
                DateTime start;
                if (!string.IsNullOrEmpty(stored) &&
                    DateTime.TryParseExact(stored, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out start))
                {
                    return start;
                }
                start = DateTime.UtcNow.Date;
                key.SetValue("TrialStart", start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                return start;
            }
        }
    }
}
