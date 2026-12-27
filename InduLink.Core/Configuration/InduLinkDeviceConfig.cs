using System;
using System.IO;

namespace InduLink.Runtime.Configuration
{
    public sealed class InduLinkDeviceRuntimeOptions
    {
        public int PollingIntervalMilliseconds { get; set; } = 1000;
        public int ReconnectDelayMilliseconds { get; set; } = 3000;
        /// <summary>0 保持固定重连周期。启用退避时，上限不能小于基础周期。</summary>
        public int MaxReconnectDelayMilliseconds { get; set; }
        public int OperationTimeoutMilliseconds { get; set; } = 5000;
        public bool ReportOnChangeOnly { get; set; }
    }

    public sealed class InduLinkDeviceConfig
    {
        public string Name { get; set; }
        public string Protocol { get; set; }
        public string DeviceId { get; set; }
        public string PointsFile { get; set; }
        public bool Enabled { get; set; } = true;
        public InduLinkDeviceRuntimeOptions Runtime { get; set; } = new InduLinkDeviceRuntimeOptions();
        public IProtocolSettings Settings { get; set; }

        public string EffectiveDeviceId
        {
            get { return string.IsNullOrWhiteSpace(DeviceId) ? Name : DeviceId; }
        }

        public string ResolvePointsFile(string configDirectory)
        {
            if (string.IsNullOrWhiteSpace(configDirectory)) throw new ArgumentException("Config directory cannot be empty.", nameof(configDirectory));
            if (string.IsNullOrWhiteSpace(PointsFile)) throw new InvalidOperationException("pointsFile cannot be empty.");
            var root = Path.GetFullPath(configDirectory);
            var candidate = Path.GetFullPath(Path.IsPathRooted(PointsFile) ? PointsFile : Path.Combine(root, PointsFile));
            var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? root
                : root + Path.DirectorySeparatorChar;
            if (!string.Equals(candidate, root, StringComparison.OrdinalIgnoreCase) &&
                !candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("pointsFile must remain inside the configuration directory.");
            return candidate;
        }
    }
}
