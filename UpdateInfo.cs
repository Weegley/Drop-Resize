using System;

namespace DropResize
{
    public class UpdateInfo
    {
        public Version Version { get; set; }
        public string VersionText { get; set; }
        public string ReleaseUrl { get; set; }
        public string ReleaseNotes { get; set; }
        public string DownloadUrl { get; set; }
        public bool UseInstaller { get; internal set; }
        internal string InstallerDigest { get; set; }
    }
}
