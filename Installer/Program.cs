using System;
using System.Linq;
using System.Windows.Forms;

namespace BimatikaInstaller
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool silent    = args.Contains("--silent", StringComparer.OrdinalIgnoreCase);
            bool uninstall = args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase);

            if (!silent)
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new InstallerForm());
                return 0;
            }

            try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }

            // --silent [--uninstall] [--versions=2024,2025]
            var versionsArg = args.FirstOrDefault(a => a.StartsWith("--versions=", StringComparison.OrdinalIgnoreCase));
            var years = versionsArg != null
                ? versionsArg.Substring("--versions=".Length)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => int.TryParse(s.Trim(), out var y) ? y : -1)
                    .Where(y => InstallLogic.SupportedYears.Contains(y))
                    .ToArray()
                : InstallLogic.SupportedYears.Where(InstallLogic.HasPayload).ToArray();

            if (years.Length == 0)
            {
                Console.WriteLine("Aucune version Revit valide a traiter (ni detectee, ni fournie via --versions=).");
                return 1;
            }

            var results = uninstall ? InstallLogic.UninstallMany(years) : InstallLogic.InstallMany(years);
            bool allOk = true;
            foreach (var (year, ok, message) in results)
            {
                Console.WriteLine(message);
                allOk &= ok;
            }
            return allOk ? 0 : 1;
        }
    }
}
