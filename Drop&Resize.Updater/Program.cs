using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace DropResize.Updater
{
    internal static class Program
    {
        private const int CopyAttempts = 30;
        private const int GracefulCloseTimeoutMilliseconds = 15000;

        private static int Main(string[] args)
        {
            if (args.Length != 5)
            {
                return 1;
            }

            int processId;
            if (!int.TryParse(args[0], out processId))
            {
                return 1;
            }

            var source = args[1];
            var targetDirectory = args[2];
            var executablePath = args[3];
            var updateRoot = args[4];

            try
            {
                // Reject an unrelated cleanup path or an installation inside the download workspace.
                if (!UpdateWorkspace.IsUpdateDirectory(updateRoot) ||
                    !UpdateWorkspace.ContainsPath(updateRoot, source) ||
                    UpdateWorkspace.ContainsPath(updateRoot, targetDirectory) ||
                    !UpdateWorkspace.ContainsPath(targetDirectory, executablePath)) return 1;
            }
            catch (Exception) { return 1; }

            try
            {
                if (!Directory.Exists(targetDirectory))
                    throw new DirectoryNotFoundException("The update source or installation directory is missing.");
                // Do not let a concurrent install/uninstall switch the update channel.
                if (Installation.IsInstalled(executablePath))
                {
                    if (!string.Equals(source, Path.Combine(updateRoot, Installation.SetupName), StringComparison.OrdinalIgnoreCase))
                        return 1;
                    using (var app = GetRunningProcess(processId))
                        if (app != null && !app.WaitForExit(GracefulCloseTimeoutMilliseconds)) return 1;
                    if (!Installation.IsInstalled(executablePath)) return 1;
                    // Only an update initiated inside the app should relaunch it. WinGet stays silent.
                    var expectedVersion = FileVersionInfo.GetVersionInfo(source).FileVersion.Trim();
                    const string options = "/PORTABLE=0 /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-";
                    using (var setup = Process.Start(new ProcessStartInfo(source, options) { UseShellExecute = false }))
                    {
                        setup.WaitForExit();
                        if (setup.ExitCode != 0) return setup.ExitCode;
                    }
                    if (!Installation.IsInstalled(executablePath) ||
                        FileVersionInfo.GetVersionInfo(executablePath).FileVersion.Trim() != expectedVersion) return 1;
                }
                else
                {
                    if (!Directory.Exists(source)) return 1;
                    CloseMainProcess(processId);
                    if (Installation.IsInstalled(executablePath)) return 1;
                    CopyDirectory(source, targetDirectory);
                }
                StartApplication(executablePath);
                return 0;
            }
            catch
            {
                return 1;
            }
            finally
            {
                UpdateWorkspace.TryDelete(updateRoot);
            }
        }

        private static Process GetRunningProcess(int processId)
        {
            try { return Process.GetProcessById(processId); }
            catch (ArgumentException) { return null; }
        }

        private static void CloseMainProcess(int processId)
        {
            try
            {
                using (var process = Process.GetProcessById(processId))
                {
                    if (!process.HasExited && process.MainWindowHandle != IntPtr.Zero)
                    {
                        process.CloseMainWindow();
                    }

                    if (!process.WaitForExit(GracefulCloseTimeoutMilliseconds) && !process.HasExited)
                    {
                        process.Kill();
                        process.WaitForExit();
                    }
                }
            }
            catch (ArgumentException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static void CopyDirectory(string sourceDirectory, string targetDirectory)
        {
            foreach (var directory in Directory.GetDirectories(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                var relativePath = GetRelativePath(sourceDirectory, directory);
                Directory.CreateDirectory(Path.Combine(targetDirectory, relativePath));
            }

            foreach (var file in Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories))
            {
                var relativePath = GetRelativePath(sourceDirectory, file);
                var destination = Path.Combine(targetDirectory, relativePath);
                var destinationDirectory = Path.GetDirectoryName(destination);

                if (!string.IsNullOrEmpty(destinationDirectory))
                {
                    Directory.CreateDirectory(destinationDirectory);
                }

                CopyFileWithRetry(file, destination);
            }
        }

        private static void CopyFileWithRetry(string source, string destination)
        {
            for (var attempt = 1; attempt <= CopyAttempts; attempt++)
            {
                try
                {
                    File.Copy(source, destination, true);
                    return;
                }
                catch (IOException)
                {
                    if (attempt == CopyAttempts)
                    {
                        throw;
                    }

                    Thread.Sleep(500);
                }
                catch (UnauthorizedAccessException)
                {
                    if (attempt == CopyAttempts)
                    {
                        throw;
                    }

                    Thread.Sleep(500);
                }
            }
        }

        private static string GetRelativePath(string root, string path)
        {
            var rootUri = new Uri(AppendDirectorySeparator(root));
            var pathUri = new Uri(path);
            return Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString())
                .Replace('/', Path.DirectorySeparatorChar);
        }

        private static string AppendDirectorySeparator(string path)
        {
            return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? path
                : path + Path.DirectorySeparatorChar;
        }

        private static void StartApplication(string executablePath)
        {
            if (!File.Exists(executablePath))
            {
                throw new FileNotFoundException("The updated application was not found.", executablePath);
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                WorkingDirectory = Path.GetDirectoryName(executablePath),
                UseShellExecute = true
            });
        }

    }
}
