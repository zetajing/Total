using System.IO;
using System.Threading;
using InduLink.Diagnostics;
using InduLink.FileTransfer.Ftp;
using NUnit.Framework;

namespace InduLink.Tests
{
    public sealed class LocalDownloadTests
    {
        private const string ORIGINAL = "original";
        private const string UPDATE = "update";
        private DirectoryInfo _folder;
        private string _destination;

        [SetUp]
        public void CreateDestination()
        {
            _folder = Directory.CreateTempSubdirectory();
            _destination = Path.Combine(_folder.FullName, "recipe.csv");
        }

        [TearDown]
        public void RemoveFolder() => _folder.Delete(true);

        [TestCase(true)]
        [TestCase(false)]
        public void PreserveOriginalUntilCommit(bool is_cancelled)
        {
            File.WriteAllText(_destination, ORIGINAL);
            var options = new FtpDownloadOptions();
            using (var download = new LocalDownload(_destination, options, NullInduLinkLogger.Instance))
            {
                File.WriteAllText(download.TransferPath, UPDATE);
                Assert.That(File.ReadAllText(_destination), Is.EqualTo(ORIGINAL));
                var token = new CancellationToken(is_cancelled);
                if (is_cancelled)
                    Assert.Throws<System.OperationCanceledException>(() => download.Commit(token));
                else
                    download.Commit(token);
            }

            var expected = is_cancelled ? ORIGINAL : UPDATE;
            Assert.That(File.ReadAllText(_destination), Is.EqualTo(expected));
            Assert.That(_folder.GetFiles(), Has.Length.EqualTo(1));
        }

        [Test]
        public void RefuseConcurrentReplacement()
        {
            var options = new FtpDownloadOptions { Overwrite = false };
            using (var download = new LocalDownload(_destination, options, NullInduLinkLogger.Instance))
            {
                File.WriteAllText(download.TransferPath, UPDATE);
                // 模拟另一个客户端先完成同名文件的下载。
                File.WriteAllText(_destination, ORIGINAL);
                Assert.Throws<IOException>(() => download.Commit(CancellationToken.None));
            }

            Assert.That(File.ReadAllText(_destination), Is.EqualTo(ORIGINAL));
            Assert.That(_folder.GetFiles(), Has.Length.EqualTo(1));
        }

        [Test]
        public void KeepPartialDownloadForResume()
        {
            var options = new FtpDownloadOptions { Resume = true };
            using (var download = new LocalDownload(_destination, options, NullInduLinkLogger.Instance))
                File.WriteAllText(download.TransferPath, UPDATE);

            Assert.That(File.ReadAllText(_destination), Is.EqualTo(UPDATE));
        }
    }
}
