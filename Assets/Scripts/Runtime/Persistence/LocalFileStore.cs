using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RubiksCubeTrainer.Core;

namespace RubiksCubeTrainer.Runtime
{
    /// <summary>
    /// Atomic single-threaded file store rooted at a single directory (Application.persistentDataPath).
    /// Zero System.Threading usage (WebGL-safe).
    /// </summary>
    public sealed class LocalFileStore : IFileStore
    {
        private readonly string _rootDir;

        public LocalFileStore(string rootDirectory)
        {
            _rootDir = rootDirectory ?? throw new ArgumentNullException(nameof(rootDirectory));
            if (!Directory.Exists(_rootDir))
            {
                Directory.CreateDirectory(_rootDir);
            }
        }

        public bool Exists(string fileName) => File.Exists(Resolve(fileName));

        public long GetByteLength(string fileName)
        {
            string path = Resolve(fileName);
            return File.Exists(path) ? new FileInfo(path).Length : 0L;
        }

        public byte[] ReadBytesLimited(string fileName, int maxBytes)
        {
            string path = Resolve(fileName);
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var buffer = new byte[Math.Min(fs.Length, maxBytes)];
                int read = 0;
                while (read < buffer.Length)
                {
                    int n = fs.Read(buffer, read, buffer.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                if (read != buffer.Length)
                {
                    Array.Resize(ref buffer, read);
                }
                return buffer;
            }
        }

        public void WriteAtomic(string fileName, string content)
        {
            string path = Resolve(fileName);
            string tmpPath = path + ".tmp";
            byte[] data = Encoding.UTF8.GetBytes(content ?? string.Empty);

            using (var fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(data, 0, data.Length);
                fs.Flush(true);
            }

            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tmpPath, path, null);
                }
                catch (PlatformNotSupportedException)
                {
                    File.Delete(path);
                    File.Move(tmpPath, path);
                }
            }
            else
            {
                File.Move(tmpPath, path);
            }
        }

        public void BackupFile(string sourceFileName, string backupFileName)
        {
            string src = Resolve(sourceFileName);
            string dst = Resolve(backupFileName);
            if (!File.Exists(src))
            {
                return;
            }
            File.Copy(src, dst, true);
        }

        public string[] ListFiles(string prefix)
        {
            if (string.IsNullOrEmpty(prefix) || prefix.Contains("..") ||
                prefix.Contains("/") || prefix.Contains("\\") || prefix.IndexOf('\0') >= 0)
            {
                throw new ArgumentException($"Invalid file prefix: '{prefix}'", nameof(prefix));
            }
            if (!Directory.Exists(_rootDir))
            {
                return Array.Empty<string>();
            }
            string[] paths = Directory.GetFiles(_rootDir, prefix + "*");
            var names = new List<string>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                names.Add(Path.GetFileName(paths[i]));
            }
            return names.ToArray();
        }

        public void DeleteFile(string fileName)
        {
            string path = Resolve(fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public string Resolve(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName.IndexOf('\0') >= 0 ||
                fileName.Contains("..") ||
                fileName.Contains("/") ||
                fileName.Contains("\\") ||
                Path.IsPathRooted(fileName) ||
                (fileName.Length >= 2 && fileName[1] == ':'))
            {
                throw new ArgumentException($"Invalid file name: '{fileName}'", nameof(fileName));
            }

            string fullRoot = Path.GetFullPath(_rootDir);
            if (!fullRoot.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                fullRoot += Path.DirectorySeparatorChar;
            }
            string fullTarget = Path.GetFullPath(Path.Combine(fullRoot, fileName));
            if (!fullTarget.StartsWith(fullRoot, StringComparison.Ordinal))
            {
                throw new ArgumentException($"Path escapes save directory: '{fileName}'", nameof(fileName));
            }
            return fullTarget;
        }
    }
}
