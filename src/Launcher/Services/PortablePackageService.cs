using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using YouhouApp.Models;

namespace YouhouApp.Services
{
    public sealed class PackageFile
    {
        public string SourcePath { get; set; }
        public string EntryPath { get; set; }
        public long Length { get; set; }
    }

    public sealed class PackagePlan
    {
        public List<PackageFile> Files { get; set; }
        public List<string> Warnings { get; set; }
        public int SiteCount { get; set; }
        public int IdentityCount { get; set; }
        public int ScriptCount { get; set; }
        public int EnabledScriptCount { get; set; }
        public long TotalBytes { get; set; }

        public PackagePlan()
        {
            Files = new List<PackageFile>();
            Warnings = new List<string>();
        }
    }

    public sealed class PackageProgress
    {
        public string CurrentFile { get; set; }
        public long ProcessedBytes { get; set; }
        public long TotalBytes { get; set; }
        public int Percent { get; set; }
    }

    public sealed class PackageResult
    {
        public bool Ok { get; set; }
        public bool Canceled { get; set; }
        public string Error { get; set; }
        public string ZipPath { get; set; }
        public long Size { get; set; }
        public string Sha256 { get; set; }
    }

    public sealed class PortablePackageService
    {
        private const int BufferSize = 1024 * 1024;
        private readonly AppPaths _paths;
        private readonly AppConfig _config;
        private readonly LogService _log;

        public PortablePackageService(AppPaths paths, AppConfig config, LogService log)
        {
            _paths = paths;
            _config = config;
            _log = log;
        }

        public PackagePlan BuildPlan()
        {
            var plan = new PackagePlan
            {
                SiteCount = _config.sites == null ? 0 : _config.sites.Count,
                IdentityCount = _config.identities == null ? 0 : _config.identities.Count,
                ScriptCount = _config.scripts == null ? 0 : _config.scripts.Count,
                EnabledScriptCount = _config.scripts == null ? 0 : _config.scripts.Count(s => s.enabled)
            };

            var errors = new List<string>();
            var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddRequiredFile(plan, errors, "YouhouBrowser.exe");
            AddRequiredFile(plan, errors, "YouhouBrowser.exe.config");
            AddRequiredFile(plan, errors, "Newtonsoft.Json.dll");

            string kernel = Path.Combine(_paths.ChromiumDir, "chromium.exe");
            if (!File.Exists(kernel))
            {
                errors.Add("缺少内核文件 chromium\\chromium.exe，无法保证目标机能打开站点");
            }
            else
            {
                AddDirectory(plan, errors, _paths.ChromiumDir, "chromium");
            }

            string licensesDir = Path.Combine(_paths.Root, "LICENSES");
            if (Directory.Exists(licensesDir))
            {
                AddDirectory(plan, errors, licensesDir, "LICENSES");
            }
            else
            {
                plan.Warnings.Add("未找到 LICENSES 目录，压缩包内将缺少 Chromium 许可文件");
            }

            AddOptionalFile(plan, errors, "LICENSE.txt");
            AddOptionalFile(plan, errors, "README.txt");

            if (_config.scripts != null)
            {
                foreach (var script in _config.scripts)
                {
                    if (script == null || string.IsNullOrWhiteSpace(script.file))
                    {
                        continue;
                    }

                    string fileName = script.file.Trim();
                    if (!string.Equals(fileName, Path.GetFileName(fileName), StringComparison.Ordinal))
                    {
                        errors.Add("脚本文件路径不合法：" + script.file);
                        continue;
                    }

                    string source = Path.Combine(_paths.ScriptsDir, fileName);
                    if (!File.Exists(source))
                    {
                        errors.Add("脚本「" + (script.name ?? fileName) + "」源文件缺失：" + fileName);
                        continue;
                    }

                    string entryPath = "data/scripts/" + fileName;
                    if (!seenFiles.Add(entryPath))
                    {
                        continue;
                    }

                    var info = new FileInfo(source);
                    if (script.size > 0 && script.size != info.Length)
                    {
                        errors.Add("脚本「" + (script.name ?? fileName) + "」大小与配置不一致，请重新导入");
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(script.sha256))
                    {
                        string actual = ComputeSha256(source);
                        if (!string.Equals(actual, script.sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add("脚本「" + (script.name ?? fileName) + "」校验值不一致，请重新导入");
                            continue;
                        }
                    }
                    else
                    {
                        plan.Warnings.Add("脚本「" + (script.name ?? fileName) + "」缺少校验值，将按当前文件打包");
                    }

                    plan.Files.Add(new PackageFile
                    {
                        SourcePath = source,
                        EntryPath = entryPath,
                        Length = info.Length
                    });
                    plan.TotalBytes += info.Length;
                }
            }

            if (plan.SiteCount == 0)
            {
                plan.Warnings.Add("当前没有站点，目标机打开后需要手动添加");
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            }

            return plan;
        }

        public PackageResult Create(
            PackagePlan plan,
            string outputZipPath,
            IProgress<PackageProgress> progress,
            CancellationToken cancellationToken)
        {
            if (plan == null)
            {
                throw new ArgumentNullException("plan");
            }
            if (string.IsNullOrWhiteSpace(outputZipPath))
            {
                throw new ArgumentException("未选择保存位置", "outputZipPath");
            }

            string fullPath = Path.GetFullPath(outputZipPath);
            if (!fullPath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                fullPath += ".zip";
            }

            string outputDir = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(outputDir))
            {
                throw new InvalidOperationException("保存路径无效");
            }

            EnsureOutputAllowed(fullPath);
            Directory.CreateDirectory(outputDir);
            EnsureFreeSpace(outputDir, plan.TotalBytes);

            string partialPath = Path.Combine(
                outputDir,
                Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".partial");
            string tempDir = Path.Combine(Path.GetTempPath(), "youhou-package-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                byte[] configBytes = BuildConfigSnapshot();
                byte[] readmeBytes = BuildPackageReadme(plan);
                long totalBytes = plan.TotalBytes + configBytes.Length + readmeBytes.Length;
                long processedBytes = 0;
                DateTime lastReport = DateTime.MinValue;
                string packageFolder = GetPackageFolderName(fullPath);

                Action<string, long> report = (currentFile, delta) =>
                {
                    processedBytes += delta;
                    if (progress == null)
                    {
                        return;
                    }
                    DateTime now = DateTime.UtcNow;
                    if (processedBytes < totalBytes && (now - lastReport).TotalMilliseconds < 100)
                    {
                        return;
                    }
                    lastReport = now;
                    progress.Report(new PackageProgress
                    {
                        CurrentFile = currentFile,
                        ProcessedBytes = processedBytes,
                        TotalBytes = totalBytes,
                        Percent = totalBytes <= 0 ? 100 : (int)Math.Min(99, processedBytes * 100 / totalBytes)
                    });
                };

                _log.Info("开始导出便携包：" + Path.GetFileName(fullPath));

                using (var fileStream = new FileStream(
                    partialPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize,
                    FileOptions.SequentialScan))
                using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create, false, Encoding.UTF8))
                {
                    AddBytesEntry(archive, packageFolder + "/config.json", configBytes, configBytes.Length, report);
                    AddBytesEntry(archive, packageFolder + "/README-PACKAGE.txt", readmeBytes, readmeBytes.Length, report);

                    foreach (var file in plan.Files)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        string entryName = packageFolder + "/" + file.EntryPath.Replace('\\', '/');
                        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                        entry.LastWriteTime = ClampZipTime(File.GetLastWriteTime(file.SourcePath));

                        using (var source = new FileStream(
                            file.SourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize,
                            FileOptions.SequentialScan))
                        using (var target = entry.Open())
                        {
                            var buffer = new byte[BufferSize];
                            int read;
                            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                target.Write(buffer, 0, read);
                                report(file.EntryPath.Replace('\\', '/'), read);
                            }
                        }
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
                File.Move(partialPath, fullPath);

                if (progress != null)
                {
                    progress.Report(new PackageProgress
                    {
                        CurrentFile = "完成",
                        ProcessedBytes = totalBytes,
                        TotalBytes = totalBytes,
                        Percent = 100
                    });
                }

                var info = new FileInfo(fullPath);
                string sha = ComputeSha256(fullPath);
                _log.Info("便携包已导出：" + Path.GetFileName(fullPath) + "（" +
                          FormatSize(info.Length) + "，站点 " + plan.SiteCount + " 个，脚本 " +
                          plan.ScriptCount + " 个）");

                return new PackageResult
                {
                    Ok = true,
                    ZipPath = fullPath,
                    Size = info.Length,
                    Sha256 = sha
                };
            }
            catch (OperationCanceledException)
            {
                TryDelete(partialPath);
                _log.Warn("导出便携包已取消");
                return new PackageResult { Ok = false, Canceled = true, Error = "已取消" };
            }
            catch (Exception ex)
            {
                TryDelete(partialPath);
                _log.Error("导出便携包失败：" + ex.Message);
                return new PackageResult { Ok = false, Error = ex.Message };
            }
            finally
            {
                TryDeleteDirectory(tempDir);
            }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024)
            {
                return bytes + " B";
            }
            if (bytes < 1024L * 1024)
            {
                return (bytes / 1024.0).ToString("0.0") + " KB";
            }
            if (bytes < 1024L * 1024 * 1024)
            {
                return (bytes / 1024.0 / 1024.0).ToString("0.0") + " MB";
            }
            return (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.00") + " GB";
        }

        private void AddRequiredFile(PackagePlan plan, List<string> errors, string fileName)
        {
            string path = Path.Combine(_paths.Root, fileName);
            if (!File.Exists(path))
            {
                errors.Add("缺少启动器文件：" + fileName);
                return;
            }
            AddFile(plan, errors, path, fileName);
        }

        private void AddOptionalFile(PackagePlan plan, List<string> errors, string fileName)
        {
            string path = Path.Combine(_paths.Root, fileName);
            if (File.Exists(path))
            {
                AddFile(plan, errors, path, fileName);
            }
            else
            {
                plan.Warnings.Add("未找到 " + fileName + "，压缩包内将不包含该文件");
            }
        }

        private void AddDirectory(PackagePlan plan, List<string> errors, string directory, string entryRoot)
        {
            try
            {
                foreach (string path in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    string relative = RelativePath(directory, path);
                    AddFile(plan, errors, path, entryRoot + "/" + relative);
                }
            }
            catch (Exception ex)
            {
                errors.Add("读取目录失败：" + directory + "；" + ex.Message);
            }
        }

        private void AddFile(PackagePlan plan, List<string> errors, string source, string entryPath)
        {
            try
            {
                var info = new FileInfo(source);
                plan.Files.Add(new PackageFile
                {
                    SourcePath = source,
                    EntryPath = entryPath.Replace('\\', '/'),
                    Length = info.Length
                });
                plan.TotalBytes += info.Length;
            }
            catch (Exception ex)
            {
                errors.Add("读取文件失败：" + source + "；" + ex.Message);
            }
        }

        private byte[] BuildConfigSnapshot()
        {
            JObject root = JObject.FromObject(_config);
            var scripts = root["scripts"] as JArray;
            if (scripts != null)
            {
                foreach (var item in scripts.OfType<JObject>())
                {
                    item.Remove("sourceFile");
                }
            }
            string json = root.ToString(Formatting.Indented);
            return new UTF8Encoding(false).GetBytes(json);
        }

        private static byte[] BuildPackageReadme(PackagePlan plan)
        {
            var builder = new StringBuilder();
            builder.AppendLine("优猴浏览器 个人便携包");
            builder.AppendLine("版本：" + PathService.VersionText);
            builder.AppendLine("打包时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            builder.AppendLine("包含：站点 " + plan.SiteCount + " 个、身份 " + plan.IdentityCount +
                               " 个、脚本 " + plan.ScriptCount + " 个（启用 " + plan.EnabledScriptCount + " 个）");
            builder.AppendLine();
            builder.AppendLine("使用方法：");
            builder.AppendLine("1. 将整个文件夹解压到可写目录或 U 盘，不要直接在压缩包内运行。");
            builder.AppendLine("2. 双击 YouhouBrowser.exe。");
            builder.AppendLine("3. 首次打开站点需要重新登录；本包不包含登录档案。");
            builder.AppendLine();
            builder.AppendLine("系统要求：Windows 10/11，自带 .NET Framework 4.8。");
            builder.AppendLine("第三方许可：见 LICENSES 目录与 LICENSE.txt。");
            builder.AppendLine("本包包含站点地址、身份名称和脚本内容，请妥善保管，不要外传。");
            return new UTF8Encoding(false).GetBytes(builder.ToString());
        }

        private static void AddBytesEntry(
            ZipArchive archive,
            string entryName,
            byte[] content,
            long length,
            Action<string, long> report)
        {
            var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            entry.LastWriteTime = ClampZipTime(DateTime.Now);
            using (var stream = entry.Open())
            {
                stream.Write(content, 0, content.Length);
            }
            report(entryName, length);
        }

        private void EnsureOutputAllowed(string fullPath)
        {
            string[] blockedDirs =
            {
                _paths.ChromiumDir,
                _paths.ScriptsDir,
                _paths.BackupDir,
                _paths.ProfilesDir,
                _paths.ExtDir,
                _paths.LogsDir,
                Path.Combine(_paths.Root, "LICENSES")
            };

            foreach (string dir in blockedDirs)
            {
                string prefix = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                                Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("请把压缩包保存到程序目录、内核目录和数据目录之外");
                }
            }
        }

        private static void EnsureFreeSpace(string directory, long inputBytes)
        {
            try
            {
                string root = Path.GetPathRoot(Path.GetFullPath(directory));
                if (string.IsNullOrEmpty(root))
                {
                    return;
                }
                var drive = new DriveInfo(root);
                long required = Math.Max(64L * 1024 * 1024, (long)(inputBytes * 0.6));
                if (drive.AvailableFreeSpace < required)
                {
                    throw new InvalidOperationException(
                        "保存位置空间不足：需要约 " + FormatSize(required) + "，当前可用 " +
                        FormatSize(drive.AvailableFreeSpace));
                }
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch
            {
                // 网络路径或无法读取容量的位置交给写入阶段报错
            }
        }

        private static string GetPackageFolderName(string zipPath)
        {
            string name = Path.GetFileNameWithoutExtension(zipPath).Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalid, '-');
            }
            name = name.Trim(' ', '.');
            return string.IsNullOrWhiteSpace(name) ? "YouhouApp-portable" : name;
        }

        private static string RelativePath(string root, string path)
        {
            string prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                            Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(path);
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetFileName(path);
            }
            return full.Substring(prefix.Length).Replace('\\', '/');
        }

        private static DateTime ClampZipTime(DateTime value)
        {
            var min = new DateTime(1980, 1, 1, 0, 0, 0, DateTimeKind.Local);
            var max = new DateTime(2107, 12, 31, 23, 59, 58, DateTimeKind.Local);
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        private static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = sha.ComputeHash(stream);
                var builder = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    builder.Append(b.ToString("X2"));
                }
                return builder.ToString();
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
            }
        }
    }
}
