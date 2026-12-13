using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DropResize
{
    public class AutoUpdateService
    {
        private const string UpdaterResourceName = "Drop&Resize.Updater.exe";
        private const string ApplicationFileName = "Drop&Resize.exe";
        private static readonly HttpClient Client = CreateClient();
        private readonly HttpClient downloadClient;
        private readonly Action<string, string, string, string, string> startUpdater;
        private readonly Func<string> getUpdaterPath;

        public AutoUpdateService() : this(Client, StartUpdater,
            () => EmbeddedExecutableCache.GetExecutablePath(UpdaterResourceName)) { }

        internal AutoUpdateService(HttpClient downloadClient,
            Action<string, string, string, string, string> startUpdater, Func<string> getUpdaterPath)
        {
            this.downloadClient = downloadClient;
            this.startUpdater = startUpdater;
            this.getUpdaterPath = getUpdaterPath;
        }

        public async Task<AutoUpdateStartResult> DownloadAndStartUpdateAsync(
            UpdateInfo updateInfo,
            Action<string> statusChanged,
            CancellationToken cancellationToken)
        {
            if (updateInfo == null)
            {
                throw new ArgumentNullException("updateInfo");
            }

            if (string.IsNullOrWhiteSpace(updateInfo.DownloadUrl))
            {
                throw new InvalidOperationException(UiText.MissingPackage);
            }

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            cancellationToken.ThrowIfCancellationRequested();
            var updateRoot = UpdateWorkspace.Create(updateInfo.Version);
            var packagePath = Path.Combine(updateRoot, updateInfo.UseInstaller ? Installation.SetupName : Installation.PortableName);
            var extractPath = Path.Combine(updateRoot, "package");
            var updaterStarted = false;

            try
            {
                statusChanged?.Invoke(UiText.Downloading);
                await DownloadFileAsync(updateInfo.DownloadUrl, packagePath, cancellationToken).ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
                statusChanged?.Invoke(UiText.PreparingUpdate);
                cancellationToken.ThrowIfCancellationRequested();
                var currentExecutable = Assembly.GetExecutingAssembly().Location;
                if (Installation.IsInstalled(currentExecutable) != updateInfo.UseInstaller)
                    throw new InvalidOperationException(UiText.ChangedInstallation);

                string source;
                if (updateInfo.UseInstaller)
                {
                    VerifyInstaller(packagePath, updateInfo);
                    source = packagePath;
                }
                else
                {
                    ZipFile.ExtractToDirectory(packagePath, extractPath);
                    source = Path.GetDirectoryName(FindPackagedExecutable(extractPath));
                }
                cancellationToken.ThrowIfCancellationRequested();
                var targetDirectory = Path.GetDirectoryName(currentExecutable);
                var updaterPath = getUpdaterPath();

                statusChanged?.Invoke(updateInfo.UseInstaller ? UiText.StartingSetup : UiText.Restarting);
                cancellationToken.ThrowIfCancellationRequested();
                startUpdater(updaterPath, source, targetDirectory, currentExecutable, updateRoot);
                // The helper keeps the download alive until Setup or the portable copy finishes.
                updaterStarted = true;

                return new AutoUpdateStartResult
                {
                    UpdaterPath = updaterPath,
                    SourceDirectory = updateInfo.UseInstaller ? updateRoot : source,
                    TargetDirectory = targetDirectory
                };
            }
            finally
            {
                if (!updaterStarted) UpdateWorkspace.TryDelete(updateRoot);
            }
        }

        internal static void VerifyInstaller(string path, UpdateInfo update)
        {
            using (var file = File.OpenRead(path))
            using (var hash = SHA256.Create())
            {
                var digest = "sha256:" + BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "");
                if (!string.Equals(digest, update.InstallerDigest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(UiText.InvalidHash);
            }
            if (FileVersionInfo.GetVersionInfo(path).FileVersion?.Trim() != update.Version.ToString())
                throw new InvalidDataException(UiText.InvalidVersion);
        }

        private static HttpClient CreateClient()
        {
            return new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };
        }

        private async Task DownloadFileAsync(string url, string destination, CancellationToken cancellationToken)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.TryAddWithoutValidation("User-Agent", "DropResize");

                using (var response = await downloadClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();

                    using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var buffer = new byte[81920];
                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                        {
                            await output.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
                        }
                    }
                }
            }
        }

        private static string FindPackagedExecutable(string extractPath)
        {
            var executable = Directory.GetFiles(extractPath, ApplicationFileName, SearchOption.AllDirectories);

            if (executable.Length == 0)
            {
                throw new InvalidOperationException(UiText.NoApplication + ApplicationFileName + ".");
            }

            return executable[0];
        }

        private static void StartUpdater(
            string updaterPath,
            string source,
            string targetDirectory,
            string executablePath,
            string updateRoot)
        {
            var currentProcess = Process.GetCurrentProcess();
            var arguments =
                currentProcess.Id + " " +
                Quote(source) + " " +
                Quote(targetDirectory) + " " +
                Quote(executablePath) + " " +
                Quote(updateRoot);

            using (var updater = Process.Start(new ProcessStartInfo
            {
                FileName = updaterPath,
                Arguments = arguments,
                WorkingDirectory = Path.GetDirectoryName(updaterPath),
                UseShellExecute = false,
                CreateNoWindow = true
            }))
            {
                if (updater == null) throw new InvalidOperationException(UiText.UpdaterFailed);
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }

    public class AutoUpdateStartResult
    {
        public string UpdaterPath { get; set; }
        public string SourceDirectory { get; set; }
        public string TargetDirectory { get; set; }
    }
}
