using System;
using System.IO;
using Microsoft.Win32;

namespace DropResize
{
    internal static class Installation
    {
        internal const string SetupName = "DropResize-Setup.exe";
        internal const string PortableName = "DropResize-Windows.zip";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Weegley.DropResize_is1";

        internal static bool IsInstalled(string executable)
        {
            // Inno uses the 32-bit per-user view even when the AnyCPU application runs as x64.
            using (var user = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry32))
            using (var key = user.OpenSubKey(UninstallKey))
            {
                return key != null && MatchesRegistration(executable, key.GetValue("InstallLocation") as string);
            }
        }

        internal static bool MatchesRegistration(string executable, string directory)
        {
            return !string.IsNullOrWhiteSpace(directory) &&
                string.Equals(Path.GetFullPath(executable), Path.GetFullPath(Path.Combine(directory, "Drop&Resize.exe")),
                    StringComparison.OrdinalIgnoreCase);
        }
    }
}
