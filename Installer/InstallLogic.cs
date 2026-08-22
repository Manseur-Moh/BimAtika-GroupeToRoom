using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BimatikaInstaller
{
    internal static class InstallLogic
    {
        // Revit 2019-2024 = build net48, Revit 2025+ = build net8.0-windows.
        // Les deux payloads sont copies (identiques au sein de chaque famille)
        // dans Payload\<annee>\ au moment du build (voir build_installer.ps1).
        public static readonly int[] SupportedYears = { 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026, 2027 };

        private static readonly string[] PayloadFiles =
        {
            "MonPlugin.dll",
            "MonPlugin.addin",
            "bimatika16.png",
            "bimatika32.png",
        };

        public static string AddinsFolder(int year) =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Autodesk", "Revit", "Addins", year.ToString());

        public static string PayloadFolder(int year) =>
            Path.Combine(AppContext.BaseDirectory, "Payload", year.ToString());

        // Un Revit est "detecte" si son installation par defaut existe.
        public static bool IsRevitInstalled(int year)
        {
            var candidates = new[]
            {
                $@"C:\Program Files\Autodesk\Revit {year}\Revit.exe",
                $@"C:\Program Files\Autodesk\Revit {year}",
            };
            return candidates.Any(File.Exists) || Directory.Exists(candidates[1]);
        }

        public static bool HasPayload(int year) =>
            Directory.Exists(PayloadFolder(year)) &&
            PayloadFiles.All(f => File.Exists(Path.Combine(PayloadFolder(year), f)));

        public static (bool ok, string message) Install(int year)
        {
            try
            {
                if (!HasPayload(year))
                    return (false, $"{year} : build introuvable dans Payload\\{year}\\.");

                string dest = AddinsFolder(year);
                Directory.CreateDirectory(dest);
                foreach (var file in PayloadFiles)
                    File.Copy(Path.Combine(PayloadFolder(year), file), Path.Combine(dest, file), overwrite: true);

                return (true, $"{year} : installe dans {dest}");
            }
            catch (Exception ex)
            {
                return (false, $"{year} : echec - {ex.Message}");
            }
        }

        public static (bool ok, string message) Uninstall(int year)
        {
            try
            {
                string dest = AddinsFolder(year);
                if (!Directory.Exists(dest))
                    return (true, $"{year} : rien a desinstaller.");

                foreach (var file in PayloadFiles)
                {
                    string path = Path.Combine(dest, file);
                    if (File.Exists(path)) File.Delete(path);
                }
                return (true, $"{year} : desinstalle.");
            }
            catch (Exception ex)
            {
                return (false, $"{year} : echec - {ex.Message}");
            }
        }

        public static List<(int year, bool ok, string message)> InstallMany(IEnumerable<int> years)
        {
            var results = new List<(int, bool, string)>();
            foreach (var y in years)
            {
                var (ok, msg) = Install(y);
                results.Add((y, ok, msg));
            }
            return results;
        }

        public static List<(int year, bool ok, string message)> UninstallMany(IEnumerable<int> years)
        {
            var results = new List<(int, bool, string)>();
            foreach (var y in years)
            {
                var (ok, msg) = Uninstall(y);
                results.Add((y, ok, msg));
            }
            return results;
        }
    }
}
