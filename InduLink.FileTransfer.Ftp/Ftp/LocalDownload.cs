using System;
using System.IO;
using System.Threading;
using InduLink.Diagnostics;

namespace InduLink.FileTransfer.Ftp
{
    internal sealed class LocalDownload : IDisposable
    {
        private readonly string _destination;
        private readonly bool _can_overwrite;
        private readonly IInduLinkLogger _logger;
        private bool _has_temporary_file;

        public string TransferPath { get; }

        public LocalDownload(string destination, FtpDownloadOptions options, IInduLinkLogger logger)
        {
            _destination = destination;
            _logger = logger;
            _can_overwrite = options.Overwrite;
            TransferPath = destination;
            // 续传需要保留原路径下的部分数据，普通下载则隔离未校验的内容。
            if (options.Resume) return;

            var parent = Path.GetDirectoryName(destination);
            TransferPath = Path.Combine(parent, Path.GetRandomFileName() + ".part");
            using var reservation = File.Open(TransferPath, FileMode.CreateNew);
            _has_temporary_file = true;
        }

        public void Commit(CancellationToken cancellation_token)
        {
            cancellation_token.ThrowIfCancellationRequested();
            if (!_has_temporary_file) return;

            // 目标可能在传输期间被其他进程创建，提交时仍需遵守覆盖选项。
            File.Move(TransferPath, _destination, _can_overwrite);
            _has_temporary_file = false;
        }

        public void Dispose()
        {
            if (!_has_temporary_file) return;
            try { File.Delete(TransferPath); }
            catch (Exception error) { _logger.Error("FTP temporary file cleanup failed.", error); }
        }
    }
}
