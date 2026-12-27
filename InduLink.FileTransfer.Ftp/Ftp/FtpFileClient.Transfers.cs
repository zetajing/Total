using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentFTP;

namespace InduLink.FileTransfer.Ftp
{
    // 传输和校验共用控制连接，必须在同一次操作锁内完成。
    public sealed partial class FtpFileClient
    {
        public async Task<FtpTransferResult> UploadFileAsync(
            string localFilePath,
            string remotePath,
            FtpUploadOptions options,
            IProgress<FtpTransferProgress> progress,
            CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(localFilePath))
                throw new ArgumentException("Local upload path is required.", nameof(localFilePath));
            var localFullPath = Path.GetFullPath(localFilePath);
            if (!File.Exists(localFullPath))
                throw new FileNotFoundException("Local upload file was not found.", localFullPath);

            options = options ?? new FtpUploadOptions();
            var resolvedTarget = _remotePath.Resolve(remotePath, false);
            var relativeTarget = _remotePath.ToRelative(remotePath);
            var fileLength = new FileInfo(localFullPath).Length;

            await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                EnsureConnected();
                if (!options.Overwrite && await _client.FileExists(resolvedTarget, cancellationToken).ConfigureAwait(false))
                    throw new IOException("The destination FTP file already exists and overwrite is disabled.");

                var uploadPath = options.Atomic
                    ? resolvedTarget + _options.AtomicUploadTemporarySuffix
                    : resolvedTarget;
                var existsMode = options.Resume ? FtpRemoteExists.Resume : FtpRemoteExists.Overwrite;
                var adapter = new FluentProgressAdapter(
                    FtpTransferDirection.Upload,
                    localFullPath,
                    relativeTarget,
                    fileLength,
                    progress);
                var status = await _client.UploadFile(
                    localFullPath,
                    uploadPath,
                    existsMode,
                    options.CreateRemoteDirectory,
                    FtpVerify.None,
                    adapter,
                    cancellationToken).ConfigureAwait(false);
                if (status == FtpStatus.Failed)
                    throw new IOException("FTP upload failed before verification.");

                var verification = options.Verify
                    ? await VerifyLocalAndRemoteAsync(localFullPath, uploadPath, cancellationToken).ConfigureAwait(false)
                    : VerificationResult.NotRequested();

                if (options.Atomic)
                {
                    var moved = await _client.MoveFile(
                        uploadPath,
                        resolvedTarget,
                        options.Overwrite ? FtpRemoteExists.Overwrite : FtpRemoteExists.Skip,
                        cancellationToken).ConfigureAwait(false);
                    if (!moved)
                        throw new IOException("FTP temporary upload could not be moved to its final destination.");
                }

                RecordSuccess();
                return new FtpTransferResult(
                    FtpTransferDirection.Upload,
                    localFullPath,
                    relativeTarget,
                    fileLength,
                    options.Resume,
                    verification.Verified,
                    verification.Method);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
                throw;
            }
            finally
            {
                _operationGate.Release();
            }
        }

        public async Task<FtpTransferResult> DownloadFileAsync(
            string remotePath,
            string localFilePath,
            FtpDownloadOptions options,
            IProgress<FtpTransferProgress> progress,
            CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(localFilePath))
                throw new ArgumentException("Local download path is required.", nameof(localFilePath));

            options = options ?? new FtpDownloadOptions();
            var resolvedSource = _remotePath.Resolve(remotePath, false);
            var relativeSource = _remotePath.ToRelative(remotePath);
            var localFullPath = Path.GetFullPath(localFilePath);
            if (!options.Resume && !options.Overwrite && File.Exists(localFullPath))
                throw new IOException("The local destination file already exists and overwrite is disabled.");
            var parent = Path.GetDirectoryName(localFullPath);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
            {
                if (!options.CreateLocalDirectory)
                    throw new DirectoryNotFoundException("The local destination directory does not exist: " + parent);
                Directory.CreateDirectory(parent);
            }

            await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                EnsureConnected();
                var remoteLength = await TryGetRemoteSizeAsync(resolvedSource, cancellationToken).ConfigureAwait(false);
                var adapter = new FluentProgressAdapter(
                    FtpTransferDirection.Download,
                    localFullPath,
                    relativeSource,
                    remoteLength,
                    progress);
                using var download = new LocalDownload(localFullPath, options, _logger);
                var status = await _client.DownloadFile(
                    download.TransferPath,
                    resolvedSource,
                    options.Resume ? FtpLocalExists.Resume : FtpLocalExists.Overwrite,
                    FtpVerify.None,
                    adapter,
                    cancellationToken).ConfigureAwait(false);
                if (status == FtpStatus.Failed)
                    throw new IOException("FTP download failed before verification.");

                var verification = options.Verify
                    ? await VerifyLocalAndRemoteAsync(
                        download.TransferPath, resolvedSource, cancellationToken).ConfigureAwait(false)
                    : VerificationResult.NotRequested();
                var finalLength = new FileInfo(download.TransferPath).Length;
                download.Commit(cancellationToken);
                RecordSuccess();
                return new FtpTransferResult(
                    FtpTransferDirection.Download,
                    localFullPath,
                    relativeSource,
                    finalLength,
                    options.Resume,
                    verification.Verified,
                    verification.Method);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
                throw;
            }
            finally
            {
                _operationGate.Release();
            }
        }

        private async Task<VerificationResult> VerifyLocalAndRemoteAsync(
            string localPath,
            string resolvedRemotePath,
            CancellationToken cancellationToken)
        {
            if (_client.HashAlgorithms != FtpHashAlgorithm.NONE)
            {
                var result = await _client.CompareFile(
                    localPath,
                    resolvedRemotePath,
                    FtpCompareOption.Checksum,
                    cancellationToken).ConfigureAwait(false);
                if (result == FtpCompareResult.Equal) return VerificationResult.Success("Checksum");
                if (result == FtpCompareResult.NotEqual)
                    throw new InvalidDataException("FTP file checksum verification failed.");
                if (result == FtpCompareResult.FileNotExisting)
                    throw new FileNotFoundException("Remote FTP file disappeared before verification.", resolvedRemotePath);
            }

            if (_client.Capabilities.Contains(FtpCapability.SIZE))
            {
                var remoteSize = await _client.GetFileSize(resolvedRemotePath, -1L, cancellationToken).ConfigureAwait(false);
                var localSize = new FileInfo(localPath).Length;
                if (remoteSize < 0) return VerificationResult.Unsupported();
                if (remoteSize != localSize)
                    throw new InvalidDataException(string.Format(
                        "FTP file size verification failed. Local={0}, Remote={1}.",
                        localSize,
                        remoteSize));
                return VerificationResult.Success("Size");
            }

            return VerificationResult.Unsupported();
        }

        private async Task<long> TryGetRemoteSizeAsync(string resolvedRemotePath, CancellationToken cancellationToken)
        {
            if (!_client.Capabilities.Contains(FtpCapability.SIZE)) return -1L;
            return await _client.GetFileSize(resolvedRemotePath, -1L, cancellationToken).ConfigureAwait(false);
        }

        private sealed class VerificationResult
        {
            private VerificationResult(bool verified, string method)
            {
                Verified = verified;
                Method = method;
            }

            public bool Verified { get; private set; }
            public string Method { get; private set; }

            public static VerificationResult Success(string method) { return new VerificationResult(true, method); }
            public static VerificationResult Unsupported() { return new VerificationResult(false, "NotSupported"); }
            public static VerificationResult NotRequested() { return new VerificationResult(false, "NotRequested"); }
        }

        private sealed class FluentProgressAdapter : IProgress<FtpProgress>
        {
            private readonly FtpTransferDirection _direction;
            private readonly string _localPath;
            private readonly string _remotePath;
            private readonly long _totalBytes;
            private readonly IProgress<FtpTransferProgress> _target;

            public FluentProgressAdapter(
                FtpTransferDirection direction,
                string localPath,
                string remotePath,
                long totalBytes,
                IProgress<FtpTransferProgress> target)
            {
                _direction = direction;
                _localPath = localPath;
                _remotePath = remotePath;
                _totalBytes = totalBytes;
                _target = target;
            }

            public void Report(FtpProgress value)
            {
                if (_target == null || value == null) return;
                _target.Report(new FtpTransferProgress(
                    _direction,
                    _localPath,
                    _remotePath,
                    value.Progress,
                    value.TransferredBytes,
                    _totalBytes,
                    value.TransferSpeed,
                    value.ETA));
            }
        }
    }
}
