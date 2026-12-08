using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.Win32;
using ModelCopier.Models;

namespace ModelCopier.Services
{
    /// <summary>Options for filtering files during backup replication.</summary>
    public sealed class BackupOptions
    {
        /// <summary>If false, skips all *.bak files (default).</summary>
        public bool IncludeBakFiles { get; init; } = false;

        /// <summary>If true, skips .This_is_multiuser_model to convert backup to single-user mode.</summary>
        public bool ExcludeMultiUserFlag { get; init; } = true;

        /// <summary>If true, skips *.locked files created during active sessions.</summary>
        public bool ExcludeLockFiles { get; init; } = true;

        /// <summary>If true, skips *.tmp temporary files.</summary>
        public bool ExcludeTmpFiles { get; init; } = true;
    }

    /// <summary>Progress snapshot reported after each file is copied.</summary>
    public sealed class BackupProgress
    {
        public int TotalFiles { get; init; }
        public int CopiedFiles { get; init; }
        public int SkippedFiles { get; init; }
        public string CurrentFile { get; init; } = string.Empty;
        public long BytesCopied { get; init; }
        public long TotalBytes { get; init; }
        public double SpeedMBps { get; init; }
        public double FilesPerSecond { get; init; }

        public double Percentage =>
            TotalFiles == 0 ? 0 : (double)CopiedFiles / TotalFiles * 100.0;
    }

    /// <summary>Outcome of a completed folder copy operation.</summary>
    public sealed class BackupResult
    {
        public int TotalFiles { get; init; }
        public int CopiedFiles { get; init; }
        public int SkippedFiles { get; init; }
        public List<string> IgnoredFiles { get; init; } = new();
        public List<string> RenamedFiles { get; init; } = new();
        public TimeSpan Duration { get; init; }
        public string DestinationPath { get; init; } = string.Empty;
    }

    /// <summary>Outcome of a live incremental folder sync operation.</summary>
    public sealed class IncrementalBackupResult
    {
        public int TotalScannedFiles { get; init; }
        public int CopiedFiles { get; init; }
        public int UnchangedFiles { get; init; }
        public int SkippedFiles { get; init; }
        public List<string> IgnoredFiles { get; init; } = new();
        public List<string> RenamedFiles { get; init; } = new();
        public List<string> UpdatedFiles { get; init; } = new();
        public TimeSpan Duration { get; init; }
        public string DestinationPath { get; init; } = string.Empty;
        public bool HasModifications => CopiedFiles > 0;
    }

    /// <summary>Information about a previous backup snapshot for inquiry.</summary>
    public sealed class BackupSnapshotInfo
    {
        public string FolderName { get; init; } = string.Empty;
        public string FullPath { get; init; } = string.Empty;
        public DateTime Timestamp { get; init; }
        public int FileCount { get; init; }
        public int SubFolderCount { get; init; }
        public string BackupType { get; init; } = string.Empty;
    }

    /// <summary>Live model statistics for integrity checking.</summary>
    public sealed class ModelStats
    {
        public int FileCount { get; init; }
        public int SubFolderCount { get; init; }
        public int BakFileCount { get; init; }
    }

    /// <summary>
    /// Performs async, recursive folder copying with Tekla-specific filtering,
    /// path structuring (<TargetRoot>\<Model>\<yyyyMM>\<dd>\<HHmm>\<Model_Suffix>),
    /// database file renaming (*.db1, *.db2 matching the new folder name),
    /// and progress reporting.
    /// </summary>
    public class BackupService
    {
        /// <summary>
        /// Constructs the standardized destination folder path according to the
        /// target hierarchy: <TargetRoot>\<ModelName>\<yyyyMM>\<dd>\<HHmm>\<ModelName>_<Suffix>
        /// Suffix is always appended to the model name folder that comes after the HHmm folder.
        /// If targetRoot already ends with modelName, duplicate modelName segment is avoided.
        /// </summary>
        public static string BuildBackupDestination(
            string targetRoot,
            string modelName,
            DateTime timestamp,
            string? suffix)
        {
            if (string.IsNullOrWhiteSpace(targetRoot))
                return string.Empty;

            string monthStamp = timestamp.ToString("yyyyMM");
            string dayStamp   = timestamp.ToString("dd");
            string timeFolder = timestamp.ToString("HHmm");

            string cleanSuffix = CleanSuffix(suffix);
            string innerModelFolder;

            if (string.IsNullOrWhiteSpace(cleanSuffix))
            {
                innerModelFolder = modelName;
            }
            else
            {
                string sep = (cleanSuffix.StartsWith("_") || cleanSuffix.StartsWith("-")) ? "" : "_";
                innerModelFolder = $"{modelName}{sep}{cleanSuffix}";
            }

            // Prevent duplicate model name folder if targetRoot already ends with modelName
            string cleanRoot = targetRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string lastFolder = Path.GetFileName(cleanRoot);
            string modelRoot = string.Equals(lastFolder, modelName, StringComparison.OrdinalIgnoreCase)
                ? cleanRoot
                : Path.Combine(cleanRoot, modelName);

            return Path.Combine(modelRoot, monthStamp, dayStamp, timeFolder, innerModelFolder);
        }

        /// <summary>Cleans, sanitizes, and ensures user-provided suffix starts with '_' if not empty.</summary>
        public static string CleanSuffix(string? suffix)
        {
            if (string.IsNullOrWhiteSpace(suffix)) return string.Empty;
            var invalidChars = Path.GetInvalidFileNameChars();
            var filtered = new string(suffix.Where(c => !invalidChars.Contains(c)).ToArray()).Trim();
            if (string.IsNullOrWhiteSpace(filtered)) return string.Empty;
            if (!filtered.StartsWith("_"))
            {
                filtered = "_" + filtered;
            }
            return filtered;
        }

        /// <summary>
        /// Computes the persistent destination folder for live incremental backups.
        /// Does NOT include timestamp subfolders (yyyyMM\dd\HHmm), maintaining a continuous mirror.
        /// Destination path: &lt;TargetRoot&gt;\&lt;ModelName&gt; or &lt;TargetRoot&gt;\&lt;ModelName&gt;_&lt;Suffix&gt;
        /// </summary>
        public static string BuildIncrementalDestination(
            string targetRoot,
            string modelName,
            string? suffix)
        {
            if (string.IsNullOrWhiteSpace(targetRoot))
                return string.Empty;

            string cleanSuffix = CleanSuffix(suffix);
            string innerModelFolder;

            if (string.IsNullOrWhiteSpace(cleanSuffix))
            {
                innerModelFolder = modelName;
            }
            else
            {
                string sep = (cleanSuffix.StartsWith("_") || cleanSuffix.StartsWith("-")) ? "" : "_";
                innerModelFolder = $"{modelName}{sep}{cleanSuffix}";
            }

            string cleanRoot = targetRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string lastFolder = Path.GetFileName(cleanRoot);

            if (string.Equals(lastFolder, innerModelFolder, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(lastFolder, modelName, StringComparison.OrdinalIgnoreCase))
            {
                return cleanRoot;
            }

            return Path.Combine(cleanRoot, innerModelFolder);
        }

        /// <summary>
        /// Copies every non-filtered file from <paramref name="sourceDir"/> (recursively) into
        /// <paramref name="targetDir"/>, creating the target directory tree as needed.
        /// Also renames *.db1, *.db1.bak, *.db2, *.db2.bak in the model root to match the target folder name.
        /// </summary>
        public async Task<BackupResult> CopyFolderAsync(
            string sourceDir,
            string targetDir,
            BackupOptions options,
            IProgress<BackupProgress>? progress,
            CancellationToken cancellationToken)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            if (!Directory.Exists(sourceDir))
                throw new DirectoryNotFoundException($"Source folder not found:\n{sourceDir}");

            string sourceModelName = Path.GetFileName(sourceDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            string targetModelName = Path.GetFileName(targetDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

            var allFiles = CollectFiles(sourceDir);
            var filesToCopy = new List<string>();
            var ignoredFiles = new List<string>();

            foreach (var file in allFiles)
            {
                if (ShouldIgnoreFile(file, options, out string reason))
                {
                    string rel = Path.GetRelativePath(sourceDir, file);
                    ignoredFiles.Add($"{rel} [{reason}]");
                }
                else
                {
                    filesToCopy.Add(file);
                }
            }

            int total = filesToCopy.Count;
            long totalBytes = filesToCopy.Sum(f => new FileInfo(f).Length);
            int copied = 0;
            long bytesCopied = 0;
            long lastSampleBytes = 0;
            double lastSampleTime = 0;
            double smoothedMBps = 0;
            var renamedFiles = new List<string>();

            Directory.CreateDirectory(targetDir);

            foreach (string srcFile in filesToCopy)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string relative = Path.GetRelativePath(sourceDir, srcFile);
                string destRelative = MapDestinationRelativePath(relative, sourceModelName, targetModelName);
                string destFile = Path.Combine(targetDir, destRelative);

                if (!string.Equals(relative, destRelative, StringComparison.OrdinalIgnoreCase))
                {
                    renamedFiles.Add($"{relative} -> {destRelative}");
                }

                string? destDir = Path.GetDirectoryName(destFile);
                if (!string.IsNullOrEmpty(destDir))
                    Directory.CreateDirectory(destDir);

                var srcInfo = new FileInfo(srcFile);
                long fileSize = srcInfo.Exists ? srcInfo.Length : 0;
                string src = srcFile;
                string dst = destFile;
                await Task.Run(() => File.Copy(src, dst, overwrite: true), cancellationToken);

                copied++;
                bytesCopied += fileSize;
                var (speedMBps, filesPerSec) = UpdateSpeedSample(
                    sw, bytesCopied, copied, ref lastSampleBytes, ref lastSampleTime, ref smoothedMBps);

                progress?.Report(new BackupProgress
                {
                    TotalFiles     = total,
                    CopiedFiles    = copied,
                    SkippedFiles   = ignoredFiles.Count,
                    CurrentFile    = destRelative,
                    BytesCopied    = bytesCopied,
                    TotalBytes     = totalBytes,
                    SpeedMBps      = speedMBps,
                    FilesPerSecond = filesPerSec
                });
            }

            // Ensure empty model directories (e.g. drawings, attributes) are also mirrored
            MirrorEmptyDirectories(sourceDir, targetDir);

            sw.Stop();

            return new BackupResult
            {
                TotalFiles      = total,
                CopiedFiles     = copied,
                SkippedFiles    = ignoredFiles.Count,
                IgnoredFiles    = ignoredFiles,
                RenamedFiles    = renamedFiles,
                Duration        = sw.Elapsed,
                DestinationPath = targetDir
            };
        }

        /// <summary>
        /// Incrementally copies only new or modified files from <paramref name="sourceDir"/> into <paramref name="targetDir"/>.
        /// Compares file size and write timestamps (with 1.0s tolerance).
        /// Preserves LastWriteTimeUtc on destination files for accurate future diffs.
        /// In incremental backup, Tekla model database files ((modelname)*.db*) in the model root
        /// have the suffix _yyyyMMdd_HHmm appended to their filename so that multiple point-in-time
        /// database backups accumulate for the user to choose from.
        /// Non-model database files (e.g. xslib.db1) and non-database files are mirrored in-place.
        /// </summary>
        public async Task<IncrementalBackupResult> CopyFolderIncrementalAsync(
            string sourceDir,
            string targetDir,
            BackupOptions options,
            IProgress<BackupProgress>? progress,
            CancellationToken cancellationToken,
            DateTime? timestamp = null)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            if (!Directory.Exists(sourceDir))
                throw new DirectoryNotFoundException($"Source folder not found:\n{sourceDir}");

            string sourceModelName = Path.GetFileName(sourceDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            string targetModelName = Path.GetFileName(targetDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            DateTime syncTimestamp = timestamp ?? DateTime.Now;

            var allFiles = CollectFiles(sourceDir);
            var validSourceFiles = new List<string>();
            var ignoredFiles = new List<string>();

            foreach (var file in allFiles)
            {
                if (ShouldIgnoreFile(file, options, out string reason))
                {
                    string rel = Path.GetRelativePath(sourceDir, file);
                    ignoredFiles.Add($"{rel} [{reason}]");
                }
                else
                {
                    validSourceFiles.Add(file);
                }
            }

            var filesToCopy = new List<(string Source, string Dest, string DestRelative)>();
            var updatedFiles = new List<string>();
            var renamedFiles = new List<string>();
            int unchanged = 0;

            foreach (string srcFile in validSourceFiles)
            {
                string relative = Path.GetRelativePath(sourceDir, srcFile);
                var srcInfo = new FileInfo(srcFile);
                bool needsCopy = false;
                string destRelative;
                string destFile;

                if (IsModelDatabaseFile(relative, sourceModelName, out string dbExt))
                {
                    // Model database file in root: append _yyyyMMdd_HHmm so multiple snapshots accumulate
                    destRelative = MapIncrementalDestinationRelativePath(relative, sourceModelName, targetModelName, syncTimestamp);
                    destFile = Path.Combine(targetDir, destRelative);

                    string cleanTarget = targetModelName.Trim();
                    bool alreadyBackedUp = HasMatchingDatabaseBackup(targetDir, cleanTarget, dbExt, srcInfo);

                    if (alreadyBackedUp)
                    {
                        needsCopy = false;
                    }
                    else
                    {
                        needsCopy = true;
                        renamedFiles.Add($"{relative} -> {destRelative}");
                    }
                }
                else
                {
                    // Regular file: continuous in-place mirror
                    destRelative = MapDestinationRelativePath(relative, sourceModelName, targetModelName);
                    destFile = Path.Combine(targetDir, destRelative);

                    if (!string.Equals(relative, destRelative, StringComparison.OrdinalIgnoreCase))
                    {
                        renamedFiles.Add($"{relative} -> {destRelative}");
                    }

                    if (!File.Exists(destFile))
                    {
                        needsCopy = true;
                    }
                    else
                    {
                        var dstInfo = new FileInfo(destFile);
                        if (srcInfo.Length != dstInfo.Length ||
                            Math.Abs((srcInfo.LastWriteTimeUtc - dstInfo.LastWriteTimeUtc).TotalSeconds) > 1.0)
                        {
                            needsCopy = true;
                        }
                    }
                }

                if (needsCopy)
                {
                    filesToCopy.Add((srcFile, destFile, destRelative));
                    updatedFiles.Add(destRelative);
                }
                else
                {
                    unchanged++;
                }
            }

            int totalToCopy = filesToCopy.Count;
            long totalBytes = filesToCopy.Sum(x => new FileInfo(x.Source).Length);
            int copied = 0;
            long bytesCopied = 0;
            long lastSampleBytes = 0;
            double lastSampleTime = 0;
            double smoothedMBps = 0;

            Directory.CreateDirectory(targetDir);

            foreach (var item in filesToCopy)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string? destDir = Path.GetDirectoryName(item.Dest);
                if (!string.IsNullOrEmpty(destDir))
                    Directory.CreateDirectory(destDir);

                var srcInfo = new FileInfo(item.Source);
                long fileSize = srcInfo.Exists ? srcInfo.Length : 0;
                string src = item.Source;
                string dst = item.Dest;

                await Task.Run(() =>
                {
                    File.Copy(src, dst, overwrite: true);
                    File.SetLastWriteTimeUtc(dst, srcInfo.LastWriteTimeUtc);
                }, cancellationToken);

                copied++;
                bytesCopied += fileSize;
                var (speedMBps, filesPerSec) = UpdateSpeedSample(
                    sw, bytesCopied, copied, ref lastSampleBytes, ref lastSampleTime, ref smoothedMBps);

                progress?.Report(new BackupProgress
                {
                    TotalFiles     = totalToCopy,
                    CopiedFiles    = copied,
                    SkippedFiles   = ignoredFiles.Count,
                    CurrentFile    = item.DestRelative,
                    BytesCopied    = bytesCopied,
                    TotalBytes     = totalBytes,
                    SpeedMBps      = speedMBps,
                    FilesPerSecond = filesPerSec
                });
            }

            // Ensure empty model directories (e.g. drawings, attributes) are mirrored
            MirrorEmptyDirectories(sourceDir, targetDir);

            sw.Stop();

            return new IncrementalBackupResult
            {
                TotalScannedFiles = validSourceFiles.Count,
                CopiedFiles       = copied,
                UnchangedFiles    = unchanged,
                SkippedFiles      = ignoredFiles.Count,
                IgnoredFiles      = ignoredFiles,
                RenamedFiles      = renamedFiles,
                UpdatedFiles      = updatedFiles,
                Duration          = sw.Elapsed,
                DestinationPath   = targetDir
            };
        }

        /// <summary>
        /// Checks whether the relative path represents a Tekla model database file (*.db1, *.db1.bak, *.db2, *.db2.bak, etc.)
        /// located directly in the root of the source model directory matching (modelname)*.db*.
        /// Non-model files such as xslib.db1, xslib.db2, and database files inside subdirectories return false.
        /// </summary>
        public static bool IsModelDatabaseFile(string relativePath, string sourceModelName, out string dbExtension)
        {
            dbExtension = string.Empty;
            if (string.IsNullOrWhiteSpace(relativePath) || string.IsNullOrWhiteSpace(sourceModelName))
                return false;

            // Database files to be renamed / timestamped MUST reside directly in the model root
            string? dirName = Path.GetDirectoryName(relativePath);
            if (!string.IsNullOrEmpty(dirName))
                return false;

            string fileName = Path.GetFileName(relativePath);
            string cleanSource = sourceModelName.Trim();

            // Strictly must start with the model folder name
            if (!fileName.StartsWith(cleanSource, StringComparison.OrdinalIgnoreCase))
                return false;

            string remainder = fileName.Substring(cleanSource.Length);

            // Matches (modelname).db1, (modelname).db1.bak, (modelname).db2, (modelname).db2.bak, (modelname).db*
            if (remainder.StartsWith(".db", StringComparison.OrdinalIgnoreCase))
            {
                dbExtension = remainder;
                return true;
            }

            // Also matches (modelname)*.db* in root
            int dbIdx = remainder.IndexOf(".db", StringComparison.OrdinalIgnoreCase);
            if (dbIdx >= 0)
            {
                dbExtension = remainder.Substring(dbIdx);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the primary .db1 file's UTC last-write timestamp in <paramref name="liveModelPath"/>.
        /// Checks &lt;ModelName&gt;.db1 first, then falls back to top-level *.db1 files (excluding xslib.db1 unless sole match).
        /// Returns null when no .db1 file exists.
        /// </summary>
        public static DateTime? GetPrimaryDb1LastWriteUtc(string liveModelPath, string modelName)
        {
            if (string.IsNullOrWhiteSpace(liveModelPath) || !Directory.Exists(liveModelPath))
                return null;

            try
            {
                if (!string.IsNullOrWhiteSpace(modelName))
                {
                    string namedDb1 = Path.Combine(liveModelPath, $"{modelName.Trim()}.db1");
                    if (File.Exists(namedDb1))
                        return File.GetLastWriteTimeUtc(namedDb1);
                }

                var topDb1s = Directory.EnumerateFiles(liveModelPath, "*.db1", SearchOption.TopDirectoryOnly).ToList();
                var preferred = topDb1s
                    .Where(p => !string.Equals(Path.GetFileName(p), "xslib.db1", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var candidates = preferred.Count > 0 ? preferred : topDb1s;
                if (candidates.Count == 0)
                    return null;

                return candidates.Max(File.GetLastWriteTimeUtc);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Determines whether the model's .db1 file has been modified since the last recorded backup watermark.
        /// Returns false when no .db1 file exists or when the timestamp matches within a 1.0s filesystem tolerance.
        /// </summary>
        public static bool IsDb1Modified(
            DateTime? currentDb1WriteUtc,
            DateTime? lastRecordedDb1WriteUtc,
            DateTime? lastBackupRunUtc)
        {
            if (!currentDb1WriteUtc.HasValue)
                return false;

            if (lastRecordedDb1WriteUtc.HasValue)
                return Math.Abs((currentDb1WriteUtc.Value - lastRecordedDb1WriteUtc.Value).TotalSeconds) > 1.0;

            if (lastBackupRunUtc.HasValue)
                return currentDb1WriteUtc.Value > lastBackupRunUtc.Value.AddSeconds(1.0);

            return true;
        }

        /// <summary>
        /// Maps the relative destination path for incremental backups.
        /// Model database files ((modelname)*.db* in root) receive a timestamp suffix (_yyyyMMdd_HHmmss)
        /// before their database extension, allowing multiple database backups to accumulate without collisions within the 5s debounce window.
        /// Other files retain their standard relative path.
        /// </summary>
        public static string MapIncrementalDestinationRelativePath(
            string relativePath,
            string sourceModelName,
            string targetModelName,
            DateTime timestamp)
        {
            if (IsModelDatabaseFile(relativePath, sourceModelName, out string dbExtension))
            {
                string cleanTarget = targetModelName.Trim();
                string timeSuffix = timestamp.ToString("yyyyMMdd_HHmmss");
                string sep = cleanTarget.EndsWith("_") ? "" : "_";
                return $"{cleanTarget}{sep}{timeSuffix}{dbExtension}";
            }

            return MapDestinationRelativePath(relativePath, sourceModelName, targetModelName);
        }

        /// <summary>
        /// Checks if an existing backup of a model database file (*.db*) already exists in the target directory
        /// with identical file size and last write time (within 1.0s tolerance), avoiding redundant copies when unchanged.
        /// </summary>
        public static bool HasMatchingDatabaseBackup(
            string targetDir,
            string cleanTarget,
            string dbExtension,
            FileInfo srcInfo)
        {
            if (!Directory.Exists(targetDir))
                return false;

            try
            {
                var dirInfo = new DirectoryInfo(targetDir);
                var candidates = dirInfo.EnumerateFiles($"{cleanTarget}*");
                foreach (var file in candidates)
                {
                    string name = file.Name;
                    if (!name.StartsWith(cleanTarget, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string remainder = name.Substring(cleanTarget.Length);

                    // Remainder must be either exactly dbExtension (e.g. ".db1") or "_<timestamp>" + dbExtension (e.g. "_20261117_1200.db1")
                    if (!remainder.Equals(dbExtension, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!remainder.EndsWith(dbExtension, StringComparison.OrdinalIgnoreCase))
                            continue;

                        // Ensure .db1 does not match .db1.bak
                        if (!dbExtension.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) &&
                            remainder.EndsWith($"{dbExtension}.bak", StringComparison.OrdinalIgnoreCase))
                            continue;

                        string middle = remainder.Substring(0, remainder.Length - dbExtension.Length);
                        if (!middle.StartsWith("_") && !middle.StartsWith("-"))
                            continue;
                    }

                    if (file.Length == srcInfo.Length &&
                        Math.Abs((srcInfo.LastWriteTimeUtc - file.LastWriteTimeUtc).TotalSeconds) <= 1.0)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                // If directory enumeration fails, return false to allow copying
            }

            return false;
        }

        /// <summary>
        /// Renames Tekla model database files ((ModelFolderName).db1, (ModelFolderName).db1.bak, 
        /// (ModelFolderName).db2, (ModelFolderName).db2.bak) in the model root
        /// to match the target model folder name, avoiding Tekla model name clash.
        /// Files whose name is not the model folder name (such as xslib.db1, xslib.db1.bak, xslib.db2, xslib.db2.bak)
        /// are NOT renamed.
        /// </summary>
        public static string MapDestinationRelativePath(string relativePath, string sourceModelName, string targetModelName)
        {
            if (string.Equals(sourceModelName, targetModelName, StringComparison.OrdinalIgnoreCase))
                return relativePath;

            string fileName = Path.GetFileName(relativePath);
            string? dirName = Path.GetDirectoryName(relativePath);

            // Renaming strictly applies only to root database files matching (ModelFolderName).db1, .db1.bak, .db2, .db2.bak
            if (string.IsNullOrEmpty(dirName))
            {
                string cleanSource = sourceModelName.Trim();
                string cleanTarget = targetModelName.Trim();

                if (string.Equals(fileName, $"{cleanSource}.db1", StringComparison.OrdinalIgnoreCase))
                    return $"{cleanTarget}.db1";

                if (string.Equals(fileName, $"{cleanSource}.db1.bak", StringComparison.OrdinalIgnoreCase))
                    return $"{cleanTarget}.db1.bak";

                if (string.Equals(fileName, $"{cleanSource}.db2", StringComparison.OrdinalIgnoreCase))
                    return $"{cleanTarget}.db2";

                if (string.Equals(fileName, $"{cleanSource}.db2.bak", StringComparison.OrdinalIgnoreCase))
                    return $"{cleanTarget}.db2.bak";
            }

            return relativePath;
        }

        // ── Disk Space & Tekla Launch Helpers ────────────────────────────

        /// <summary>Returns available free space in bytes on the drive containing the specified path.</summary>
        public static long GetDriveFreeSpace(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return -1;
            try
            {
                string fullPath = Path.GetFullPath(path);
                string? root = Path.GetPathRoot(fullPath);
                if (!string.IsNullOrEmpty(root) && Directory.Exists(root))
                {
                    var drive = new DriveInfo(root);
                    return drive.AvailableFreeSpace;
                }
            }
            catch { }
            return -1;
        }

        /// <summary>Calculates total bytes for files to be copied from a directory.</summary>
        public static long GetDirectorySize(string directory, BackupOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                return 0;

            long totalBytes = 0;
            try
            {
                var allFiles = CollectFiles(directory);
                foreach (var f in allFiles)
                {
                    if (options != null && ShouldIgnoreFile(f, options, out _))
                        continue;

                    try
                    {
                        totalBytes += new FileInfo(f).Length;
                    }
                    catch { }
                }
            }
            catch { }
            return totalBytes;
        }

        /// <summary>Formats bytes into human readable format (e.g. 1.25 GB, 350 MB).</summary>
        public static string FormatBytes(long bytes)
        {
            if (bytes < 0) return "Unknown";
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int i = 0;
            double d = bytes;
            while (d >= 1024 && i < suffixes.Length - 1)
            {
                d /= 1024;
                i++;
            }
            return $"{d:0.##} {suffixes[i]}";
        }

        /// <summary>Result of attempting to launch a model in its matching Tekla Structures version.</summary>
        public sealed record TeklaLaunchResult(
            bool Success,
            string? ModelVersion,
            string? LaunchedExePath,
            bool MissingRequiredVersion,
            string? ErrorMessage);

        /// <summary>
        /// Reads the required Tekla Structures version from TeklaStructuresModel.xml in the model folder.
        /// Checks &lt;ProductVersion&gt;, &lt;Version&gt;, and related tags/attributes.
        /// </summary>
        public static string? GetModelTeklaVersion(string modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath) || !Directory.Exists(modelPath))
                return null;

            string xmlPath = Path.Combine(modelPath, "TeklaStructuresModel.xml");
            if (!File.Exists(xmlPath))
                return null;

            try
            {
                var doc = XDocument.Load(xmlPath);
                if (doc.Root == null) return null;

                string[] preferredTags = { "ProductVersion", "Version", "TeklaVersion", "TeklaStructuresVersion", "SavedVersion" };
                foreach (var tag in preferredTags)
                {
                    var elem = doc.Descendants()
                                  .FirstOrDefault(e => e.Name.LocalName.Equals(tag, StringComparison.OrdinalIgnoreCase)
                                                       && !string.IsNullOrWhiteSpace(e.Value));
                    if (elem != null)
                        return elem.Value.Trim();
                }

                foreach (var attrName in preferredTags)
                {
                    var attr = doc.Descendants()
                                  .SelectMany(e => e.Attributes())
                                  .FirstOrDefault(a => a.Name.LocalName.Equals(attrName, StringComparison.OrdinalIgnoreCase)
                                                       && !string.IsNullOrWhiteSpace(a.Value));
                    if (attr != null)
                        return attr.Value.Trim();
                }
            }
            catch
            {
                // Ignore malformed XML and fall back safely
            }

            return null;
        }

        /// <summary>
        /// Normalizes a Tekla version string (e.g. "2024.0.1234", "2023.0 SP2", "2019i")
        /// to its core release key ("2024.0", "2023.0", "2019i").
        /// </summary>
        public static string NormalizeTeklaVersionKey(string versionString)
        {
            if (string.IsNullOrWhiteSpace(versionString))
                return string.Empty;

            var match = Regex.Match(versionString.Trim(), @"(\d+(?:\.\d+)?i?)", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value : versionString.Trim();
        }

        /// <summary>Finds installed TeklaStructures.exe binaries on the machine (standard folders + registry).</summary>
        public static List<string> FindTeklaInstallations()
        {
            var found = new List<string>();
            var searchBases = new List<string>
            {
                @"C:\Program Files\Trimble\Tekla Structures",
                @"C:\Program Files\Tekla Structures",
                @"C:\TeklaStructures"
            };

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrWhiteSpace(pf))
            {
                searchBases.Add(Path.Combine(pf, "Trimble", "Tekla Structures"));
                searchBases.Add(Path.Combine(pf, "Tekla Structures"));
            }
            if (!string.IsNullOrWhiteSpace(pf86))
            {
                searchBases.Add(Path.Combine(pf86, "Trimble", "Tekla Structures"));
                searchBases.Add(Path.Combine(pf86, "Tekla Structures"));
            }

            foreach (var b in searchBases.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (Directory.Exists(b))
                {
                    try
                    {
                        var matches = Directory.GetFiles(b, "TeklaStructures.exe", SearchOption.AllDirectories);
                        found.AddRange(matches);
                    }
                    catch { }
                }
            }

            // Also inspect Windows Registry for custom install locations (e.g. non-C: drives)
            FindTeklaFromRegistry(Registry.LocalMachine, @"SOFTWARE\Trimble\Tekla Structures", found);
            FindTeklaFromRegistry(Registry.LocalMachine, @"SOFTWARE\Tekla\Structures", found);
            FindTeklaFromRegistry(Registry.CurrentUser, @"SOFTWARE\Trimble\Tekla Structures", found);

            return found
                .Where(File.Exists)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(p => p)
                .ToList();
        }

        private static void FindTeklaFromRegistry(RegistryKey root, string subKeyPath, List<string> found)
        {
            try
            {
                using var baseKey = root.OpenSubKey(subKeyPath);
                if (baseKey == null) return;

                foreach (var verName in baseKey.GetSubKeyNames())
                {
                    using var verKey = baseKey.OpenSubKey(verName);
                    if (verKey == null) continue;

                    CollectTeklaExeFromKey(verKey, found);
                    using var setupKey = verKey.OpenSubKey("setup");
                    if (setupKey != null)
                        CollectTeklaExeFromKey(setupKey, found);
                }
            }
            catch { }
        }

        private static void CollectTeklaExeFromKey(RegistryKey key, List<string> found)
        {
            string[] dirValueNames = { "MainDir", "InstallDir", "BinDir", "TS_BIN", "InstallPath" };
            foreach (var valName in dirValueNames)
            {
                if (key.GetValue(valName) is string dir && !string.IsNullOrWhiteSpace(dir))
                {
                    string[] candidates =
                    {
                        Path.Combine(dir, "TeklaStructures.exe"),
                        Path.Combine(dir, "bin", "TeklaStructures.exe"),
                        Path.Combine(dir, "nt", "bin", "TeklaStructures.exe")
                    };
                    foreach (var c in candidates)
                    {
                        if (File.Exists(c))
                            found.Add(c);
                    }
                }
            }
        }

        /// <summary>
        /// Selects the installed TeklaStructures.exe matching the specified version string.
        /// Checks saved version overrides first, then scores folder names and FileVersionInfo.
        /// </summary>
        public static string? FindMatchingTeklaExecutable(
            string requiredVersion,
            IEnumerable<string> candidates,
            IDictionary<string, string>? savedVersionPaths = null)
        {
            string normalizedTarget = NormalizeTeklaVersionKey(requiredVersion);
            if (string.IsNullOrWhiteSpace(normalizedTarget))
                return null;

            if (savedVersionPaths != null)
            {
                if (savedVersionPaths.TryGetValue(requiredVersion, out string? exactSaved) && File.Exists(exactSaved))
                    return exactSaved;
                if (savedVersionPaths.TryGetValue(normalizedTarget, out string? normSaved) && File.Exists(normSaved))
                    return normSaved;
            }

            string? bestPath = null;
            int bestScore = 0;

            foreach (var exe in candidates)
            {
                if (!File.Exists(exe)) continue;
                int score = ScoreExeVersionMatch(exe, requiredVersion, normalizedTarget);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPath = exe;
                }
            }

            return bestScore > 0 ? bestPath : null;
        }

        private static int ScoreExeVersionMatch(string exePath, string requiredVersion, string normalizedTarget)
        {
            // Collect candidate version strings from directory segments and FileVersionInfo
            var signals = new List<string>();
            try
            {
                var segments = exePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                signals.AddRange(segments);
            }
            catch { }

            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(exePath);
                if (!string.IsNullOrWhiteSpace(fvi.ProductVersion)) signals.Add(fvi.ProductVersion);
                if (!string.IsNullOrWhiteSpace(fvi.FileVersion)) signals.Add(fvi.FileVersion);
            }
            catch { }

            int maxScore = 0;
            bool targetHasDot = normalizedTarget.Contains('.');
            string targetMajorWithI = normalizedTarget.Split('.')[0]; // e.g. "2024" or "2019i"

            foreach (var sig in signals)
            {
                if (sig.Equals(requiredVersion, StringComparison.OrdinalIgnoreCase))
                    maxScore = Math.Max(maxScore, 100);

                string normSig = NormalizeTeklaVersionKey(sig);
                if (string.IsNullOrWhiteSpace(normSig)) continue;

                if (normSig.Equals(normalizedTarget, StringComparison.OrdinalIgnoreCase))
                {
                    maxScore = Math.Max(maxScore, 90);
                    continue;
                }

                // e.g., model says "2024" and folder says "2024.0" (or vice versa), but never match "2019" with "2019i"
                if (!targetHasDot && normSig.Equals(targetMajorWithI + ".0", StringComparison.OrdinalIgnoreCase))
                    maxScore = Math.Max(maxScore, 75);
                else if (targetHasDot && normalizedTarget.EndsWith(".0", StringComparison.OrdinalIgnoreCase)
                         && normSig.Equals(targetMajorWithI, StringComparison.OrdinalIgnoreCase))
                    maxScore = Math.Max(maxScore, 70);
            }

            return maxScore;
        }

        /// <summary>
        /// Launches a model folder in the exact Tekla Structures version specified by TeklaStructuresModel.xml.
        /// If TeklaStructuresModel.xml specifies a version that is not installed/configured, fails safely
        /// with MissingRequiredVersion = true instead of opening in a mismatched Tekla version.
        /// </summary>
        public static TeklaLaunchResult LaunchInTekla(
            string modelPath,
            string? customTeklaExe = null,
            IDictionary<string, string>? savedVersionPaths = null)
        {
            if (!Directory.Exists(modelPath))
                return new TeklaLaunchResult(false, null, null, false, $"Model directory does not exist:\n{modelPath}");

            string? modelVersion = GetModelTeklaVersion(modelPath);
            var installed = FindTeklaInstallations();

            if (!string.IsNullOrWhiteSpace(customTeklaExe) && File.Exists(customTeklaExe)
                && !installed.Contains(customTeklaExe, StringComparer.OrdinalIgnoreCase))
            {
                installed.Add(customTeklaExe);
            }

            string? exePath;
            if (!string.IsNullOrWhiteSpace(modelVersion))
            {
                exePath = FindMatchingTeklaExecutable(modelVersion, installed, savedVersionPaths);
                if (string.IsNullOrWhiteSpace(exePath))
                {
                    return new TeklaLaunchResult(
                        Success: false,
                        ModelVersion: modelVersion,
                        LaunchedExePath: null,
                        MissingRequiredVersion: true,
                        ErrorMessage: $"Tekla Structures version '{modelVersion}' (from TeklaStructuresModel.xml) was not found on this machine.");
                }
            }
            else
            {
                exePath = (!string.IsNullOrWhiteSpace(customTeklaExe) && File.Exists(customTeklaExe))
                    ? customTeklaExe
                    : installed.FirstOrDefault();

                if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
                {
                    return new TeklaLaunchResult(
                        Success: false,
                        ModelVersion: null,
                        LaunchedExePath: null,
                        MissingRequiredVersion: false,
                        ErrorMessage: "TeklaStructures.exe could not be detected automatically.");
                }
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = $"\"{modelPath}\"",
                    UseShellExecute = true
                });
                return new TeklaLaunchResult(true, modelVersion, exePath, false, null);
            }
            catch (Exception ex)
            {
                return new TeklaLaunchResult(false, modelVersion, exePath, false, ex.Message);
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────

        private static (double SpeedMBps, double FilesPerSecond) UpdateSpeedSample(
            Stopwatch sw,
            long bytesCopied,
            int copiedFiles,
            ref long lastSampleBytes,
            ref double lastSampleTimeSec,
            ref double smoothedMBps)
        {
            double elapsedSec = Math.Max(0.005, sw.Elapsed.TotalSeconds);
            double overallMBps = bytesCopied / (1024.0 * 1024.0) / elapsedSec;
            double dt = elapsedSec - lastSampleTimeSec;

            if (dt >= 0.12)
            {
                double instantMBps = (bytesCopied - lastSampleBytes) / (1024.0 * 1024.0) / dt;
                smoothedMBps = smoothedMBps <= 0.01 ? instantMBps : (smoothedMBps * 0.55) + (instantMBps * 0.45);
                lastSampleBytes = bytesCopied;
                lastSampleTimeSec = elapsedSec;
            }
            else if (smoothedMBps <= 0.01)
            {
                smoothedMBps = overallMBps;
            }

            double filesPerSec = copiedFiles / elapsedSec;
            return (Math.Max(0.0, smoothedMBps), Math.Max(0.0, filesPerSec));
        }

        private static bool ShouldIgnoreFile(string filePath, BackupOptions options, out string reason)
        {
            string fileName = Path.GetFileName(filePath);
            string ext = Path.GetExtension(filePath);

            if (options.ExcludeMultiUserFlag &&
                (string.Equals(fileName, ".This_is_multiuser_model", StringComparison.OrdinalIgnoreCase) ||
                 fileName.EndsWith(".This_is_multiuser_model", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(ext, ".This_is_multiuser_model", StringComparison.OrdinalIgnoreCase)))
            {
                reason = "Converted to single-user mode";
                return true;
            }

            if (options.ExcludeLockFiles &&
                (string.Equals(ext, ".locked", StringComparison.OrdinalIgnoreCase) ||
                 fileName.EndsWith(".locked", StringComparison.OrdinalIgnoreCase)))
            {
                reason = "Active lock file";
                return true;
            }

            if (options.ExcludeTmpFiles &&
                string.Equals(ext, ".tmp", StringComparison.OrdinalIgnoreCase))
            {
                reason = "Temporary file";
                return true;
            }

            if (!options.IncludeBakFiles &&
                (string.Equals(ext, ".bak", StringComparison.OrdinalIgnoreCase) ||
                 fileName.EndsWith(".bak", StringComparison.OrdinalIgnoreCase)))
            {
                reason = "Tekla backup file (*.bak)";
                return true;
            }

            reason = string.Empty;
            return false;
        }

        private static List<string> CollectFiles(string directory)
        {
            var files = new List<string>();
            try
            {
                files.AddRange(Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly));
                foreach (string sub in Directory.GetDirectories(directory))
                    files.AddRange(CollectFiles(sub));
            }
            catch (UnauthorizedAccessException) { /* skip inaccessible dirs */ }
            catch (IOException)                 { /* skip IO errors           */ }
            return files;
        }

        private static void MirrorEmptyDirectories(string sourceDir, string targetDir)
        {
            try
            {
                foreach (string subDir in Directory.GetDirectories(sourceDir, "*", SearchOption.AllDirectories))
                {
                    string rel = Path.GetRelativePath(sourceDir, subDir);
                    string destSub = Path.Combine(targetDir, rel);
                    if (!Directory.Exists(destSub))
                        Directory.CreateDirectory(destSub);
                }
            }
            catch { }
        }

        /// <summary>Scans live model directory and returns file/folder stats.</summary>
        public static ModelStats GetModelStats(string modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath) || !Directory.Exists(modelPath))
                return new ModelStats();

            try
            {
                int fileCount = Directory.GetFiles(modelPath, "*", SearchOption.AllDirectories).Length;
                int bakCount = Directory.GetFiles(modelPath, "*.bak", SearchOption.AllDirectories).Length;
                int folderCount = Directory.GetDirectories(modelPath, "*", SearchOption.AllDirectories).Length;

                return new ModelStats
                {
                    FileCount = Math.Max(0, fileCount - bakCount),
                    BakFileCount = bakCount,
                    SubFolderCount = folderCount
                };
            }
            catch
            {
                return new ModelStats();
            }
        }

        /// <summary>Finds today's backup snapshots under <TargetRoot>\<ModelName>\<yyyyMM>\<dd>\.</summary>
        public static List<BackupSnapshotInfo> GetTodayBackups(string targetRoot, string modelName, string backupType)
        {
            var list = new List<BackupSnapshotInfo>();
            if (string.IsNullOrWhiteSpace(targetRoot))
                return list;

            string cleanRoot = targetRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string lastFolder = Path.GetFileName(cleanRoot);
            string modelRoot = string.Equals(lastFolder, modelName, StringComparison.OrdinalIgnoreCase)
                ? cleanRoot
                : Path.Combine(cleanRoot, modelName);

            if (!Directory.Exists(modelRoot))
                return list;

            string todayFolder = Path.Combine(
                modelRoot,
                DateTime.Now.ToString("yyyyMM"),
                DateTime.Now.ToString("dd"));

            if (!Directory.Exists(todayFolder))
                return list;

            try
            {
                var dirs = new DirectoryInfo(todayFolder).GetDirectories()
                    .OrderByDescending(d => d.CreationTime)
                    .Take(10);

                foreach (var dir in dirs)
                {
                    // Find the inner model folder (e.g. ModelName_Bak or ModelName)
                    var subDirs = dir.GetDirectories();
                    var modelDir = subDirs.FirstOrDefault(d => d.Name.StartsWith(modelName, StringComparison.OrdinalIgnoreCase))
                                   ?? subDirs.FirstOrDefault();

                    string searchPath = modelDir?.FullName ?? dir.FullName;
                    string displayLabel = modelDir != null ? $"{dir.Name}  ({modelDir.Name})" : dir.Name;

                    int fileCount = 0;
                    int subFolderCount = 0;

                    try
                    {
                        int allFiles = Directory.GetFiles(searchPath, "*", SearchOption.AllDirectories).Length;
                        int bakFiles = Directory.GetFiles(searchPath, "*.bak", SearchOption.AllDirectories).Length
                                     + Directory.GetFiles(searchPath, "*.tmp", SearchOption.AllDirectories).Length
                                     + Directory.GetFiles(searchPath, "*.locked", SearchOption.AllDirectories).Length;
                        fileCount = Math.Max(0, allFiles - bakFiles);
                        subFolderCount = Directory.GetDirectories(searchPath, "*", SearchOption.AllDirectories).Length;
                    }
                    catch { }

                    list.Add(new BackupSnapshotInfo
                    {
                        FolderName     = displayLabel,
                        FullPath       = searchPath,
                        Timestamp      = dir.CreationTime,
                        FileCount      = fileCount,
                        SubFolderCount = subFolderCount,
                        BackupType     = backupType
                    });
                }
            }
            catch { }

            return list;
        }

        /// <summary>Appends a structured record of a completed backup to Records.txt.</summary>
        public static void AppendRecord(
            string recordFilePath,
            string userName,
            string modelName,
            string destinationPath,
            TimeSpan duration,
            IReadOnlyList<string> ignoredFiles,
            IReadOnlyList<string>? renamedFiles = null)
        {
            try
            {
                using var writer = File.AppendText(recordFilePath);
                writer.WriteLine("----------------------------------------------------------------------");
                writer.WriteLine($"Timestamp    : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"UserName     : {userName}");
                writer.WriteLine($"Model        : {modelName}");
                writer.WriteLine($"Destination  : {destinationPath}");
                writer.WriteLine($"Time taken   : {duration.Minutes} min {duration.Seconds}.{duration.Milliseconds / 100:0} sec");

                if (renamedFiles != null && renamedFiles.Count > 0)
                {
                    writer.WriteLine($"Renamed database files ({renamedFiles.Count}):");
                    foreach (var r in renamedFiles)
                    {
                        writer.WriteLine($"  * {r}");
                    }
                }

                writer.WriteLine($"Files skipped: {ignoredFiles.Count}");
                if (ignoredFiles.Count > 0)
                {
                    writer.WriteLine("List of files not copied:");
                    foreach (var f in ignoredFiles)
                    {
                        writer.WriteLine($"  - {f}");
                    }
                }
                writer.WriteLine();
            }
            catch { }
        }

        /// <summary>Appends a structured record of an incremental sync to Records.txt.</summary>
        public static void AppendIncrementalRecord(
            string recordFilePath,
            string userName,
            string modelName,
            string destinationPath,
            IncrementalBackupResult result)
        {
            try
            {
                using var writer = File.AppendText(recordFilePath);
                writer.WriteLine("----------------------------------------------------------------------");
                writer.WriteLine($"[INCREMENTAL SYNC] Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"UserName     : {userName}");
                writer.WriteLine($"Model        : {modelName}");
                writer.WriteLine($"Destination  : {destinationPath}");
                writer.WriteLine($"Time taken   : {result.Duration.Minutes} min {result.Duration.Seconds}.{result.Duration.Milliseconds / 100:0} sec");
                writer.WriteLine($"Total Scanned: {result.TotalScannedFiles}");
                writer.WriteLine($"Files Updated: {result.CopiedFiles} (new or modified)");
                writer.WriteLine($"Unchanged    : {result.UnchangedFiles}");
                writer.WriteLine($"Files Skipped: {result.SkippedFiles} (*.bak, *.locked, *.tmp, etc.)");

                if (result.RenamedFiles.Count > 0)
                {
                    writer.WriteLine($"Renamed database files ({result.RenamedFiles.Count}):");
                    foreach (var r in result.RenamedFiles)
                    {
                        writer.WriteLine($"  * {r}");
                    }
                }

                if (result.UpdatedFiles.Count > 0 && result.UpdatedFiles.Count <= 20)
                {
                    writer.WriteLine("Updated files:");
                    foreach (var u in result.UpdatedFiles)
                        writer.WriteLine($"  * {u}");
                }
                else if (result.UpdatedFiles.Count > 20)
                {
                    writer.WriteLine($"Updated files ({result.UpdatedFiles.Count} total - showing first 15):");
                    foreach (var u in result.UpdatedFiles.Take(15))
                        writer.WriteLine($"  * {u}");
                    writer.WriteLine($"  ... and {result.UpdatedFiles.Count - 15} more files.");
                }

                writer.WriteLine();
            }
            catch { }
        }

        /// <summary>Parses structured audit history blocks from Records.txt (newest first).</summary>
        public static List<ReplicationRecordItem> ParseRecords(string recordFilePath, IEnumerable<ModelEntry>? knownModels = null)
        {
            var items = new List<ReplicationRecordItem>();
            if (string.IsNullOrWhiteSpace(recordFilePath) || !File.Exists(recordFilePath))
                return items;

            var modelsList = knownModels?.ToList() ?? new List<ModelEntry>();

            try
            {
                string content = File.ReadAllText(recordFilePath);
                string[] blocks = content.Split(
                    new[] { "----------------------------------------------------------------------" },
                    StringSplitOptions.RemoveEmptyEntries);

                foreach (string raw in blocks)
                {
                    string trimmed = raw.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed)) continue;

                    DateTime timestamp = DateTime.MinValue;
                    bool isIncremental = false;
                    string userName = string.Empty;
                    string modelName = string.Empty;
                    string destination = string.Empty;
                    string duration = "—";
                    string skipped = string.Empty;
                    string updated = string.Empty;
                    string renamed = string.Empty;

                    foreach (string rawLine in trimmed.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
                    {
                        string line = rawLine.Trim();
                        if (line.StartsWith("[INCREMENTAL SYNC] Timestamp:", StringComparison.OrdinalIgnoreCase))
                        {
                            isIncremental = true;
                            DateTime.TryParse(line["[INCREMENTAL SYNC] Timestamp:".Length..].Trim(), out timestamp);
                        }
                        else if (line.StartsWith("Timestamp", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            DateTime.TryParse(line[(line.IndexOf(':') + 1)..].Trim(), out timestamp);
                        }
                        else if (line.StartsWith("UserName", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            userName = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Model", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            modelName = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Destination", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            destination = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Time taken", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            duration = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Files Updated", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            updated = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Files skipped", StringComparison.OrdinalIgnoreCase) && line.Contains(':'))
                        {
                            skipped = line[(line.IndexOf(':') + 1)..].Trim();
                        }
                        else if (line.StartsWith("Renamed database files", StringComparison.OrdinalIgnoreCase))
                        {
                            renamed = line;
                        }
                    }

                    if (string.IsNullOrWhiteSpace(modelName) && timestamp == DateTime.MinValue)
                        continue;

                    string recType = "Backup";
                    if (isIncremental)
                    {
                        recType = "Incremental";
                    }
                    else if (!string.IsNullOrWhiteSpace(destination))
                    {
                        var matched = modelsList.FirstOrDefault(m =>
                            (!string.IsNullOrWhiteSpace(m.ReserveTargetPath) && destination.StartsWith(m.ReserveTargetPath, StringComparison.OrdinalIgnoreCase)) ||
                            (!string.IsNullOrWhiteSpace(m.CheckerTargetPath) && destination.StartsWith(m.CheckerTargetPath, StringComparison.OrdinalIgnoreCase)));

                        if (matched != null)
                        {
                            if (!string.IsNullOrWhiteSpace(matched.ReserveTargetPath) &&
                                destination.StartsWith(matched.ReserveTargetPath, StringComparison.OrdinalIgnoreCase))
                                recType = "Reserve";
                            else if (!string.IsNullOrWhiteSpace(matched.CheckerTargetPath) &&
                                destination.StartsWith(matched.CheckerTargetPath, StringComparison.OrdinalIgnoreCase))
                                recType = "Checker";
                        }
                        else if (destination.Contains("Checker", StringComparison.OrdinalIgnoreCase))
                        {
                            recType = "Checker";
                        }
                        else if (destination.Contains("Reserve", StringComparison.OrdinalIgnoreCase))
                        {
                            recType = "Reserve";
                        }
                    }

                    var summaryParts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(updated)) summaryParts.Add($"Updated: {updated}");
                    if (!string.IsNullOrWhiteSpace(renamed)) summaryParts.Add(renamed);
                    if (!string.IsNullOrWhiteSpace(skipped)) summaryParts.Add($"Skipped: {skipped}");

                    items.Add(new ReplicationRecordItem
                    {
                        Timestamp = timestamp,
                        RecordType = recType,
                        ModelName = modelName,
                        UserName = userName,
                        DestinationPath = destination,
                        DurationText = duration,
                        SummaryText = summaryParts.Count > 0 ? string.Join(" • ", summaryParts) : "Completed",
                        RawBlock = trimmed
                    });
                }
            }
            catch { }

            items.Reverse(); // Newest entries first
            return items;
        }
    }
}
