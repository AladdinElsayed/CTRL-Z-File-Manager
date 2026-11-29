using File_Manager;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace File_Manager
{
    public class ThreadedTasksManager
    {
        private readonly SyncLogger _logger;
        private volatile bool _cancelRequested = false;
        private int _threadCounter = 1;

        public event Action<string, int, string, bool> OnProgressChanged;

        public ThreadedTasksManager(SyncLogger logger)
        {
            _logger = logger;
        }

        public void CancelCurrentTask()
        {
            _cancelRequested = true;
        }

        private string CreateThreadName()
        {
            int id = Interlocked.Increment(ref _threadCounter);
            return $"Thread-{id}";
        }

        public void ReadFileAsync(string filePath, Action<string> onCompleted, Action<string> onError)
        {
            string fileName = Path.GetFileName(filePath);
            string tName = CreateThreadName();
            _cancelRequested = false;

            Thread thread = new Thread(() =>
            {
                try
                {
                    _logger.Log($"Reading file: {fileName} ...");
                    OnProgressChanged?.Invoke($"Reading {fileName} ...", 30, tName, true);
                    Thread.Sleep(250);

                    string content = File.ReadAllText(filePath);

                    OnProgressChanged?.Invoke($"Reading {fileName} ...", 100, tName, false);
                    _logger.Log($"Read completed: {fileName}");
                    onCompleted?.Invoke(content);
                }
                catch (Exception ex)
                {
                    OnProgressChanged?.Invoke("Read failed", 0, tName, false);
                    onError?.Invoke(ex.Message);
                }
            })
            { IsBackground = true, Name = tName };

            thread.Start();
        }

        public void WriteFileAsync(string filePath, string content, Action onCompleted, Action<string> onError)
        {
            string fileName = Path.GetFileName(filePath);
            string tName = CreateThreadName();
            _cancelRequested = false;

            Thread thread = new Thread(() =>
            {
                try
                {
                    _logger.Log($"Writing to file: {fileName} ...");
                    OnProgressChanged?.Invoke($"Writing {fileName} ...", 45, tName, true);
                    Thread.Sleep(300);

                    File.WriteAllText(filePath, content);

                    OnProgressChanged?.Invoke($"Writing {fileName} ...", 100, tName, false);
                    _logger.Log($"Write completed: {fileName}");
                    onCompleted?.Invoke();
                }
                catch (Exception ex)
                {
                    OnProgressChanged?.Invoke("Write failed", 0, tName, false);
                    onError?.Invoke(ex.Message);
                }
            })
            { IsBackground = true, Name = tName };

            thread.Start();
        }

        public void CopyOrMoveAsync(string sourcePath, string destFolder, bool isMove, Action onCompleted, Action<string> onError)
        {
            string fileName = Path.GetFileName(sourcePath);
            string destPath = Path.Combine(destFolder, fileName);

            if (string.Equals(sourcePath, destPath, StringComparison.OrdinalIgnoreCase))
            {
                destPath = Path.Combine(destFolder, $"{Path.GetFileNameWithoutExtension(fileName)}_Copy{Path.GetExtension(fileName)}");
            }

            string tName = CreateThreadName();
            string actionWord = isMove ? "Moving" : "Copying";
            _cancelRequested = false;

            Thread thread = new Thread(() =>
            {
                try
                {
                    _logger.Log($"{actionWord}: {fileName} ...");
                    OnProgressChanged?.Invoke($"{actionWord} {fileName} ...", 0, tName, true);

                    byte[] buffer = new byte[65536];
                    long totalBytes = new FileInfo(sourcePath).Length;
                    long copiedBytes = 0;

                    using (FileStream src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read))
                    using (FileStream dst = new FileStream(destPath, FileMode.Create, FileAccess.Write))
                    {
                        int read;
                        while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (_cancelRequested)
                            {
                                dst.Close();
                                if (File.Exists(destPath)) File.Delete(destPath);
                                OnProgressChanged?.Invoke($"{actionWord} cancelled", 0, tName, false);
                                _logger.Log($"{actionWord} cancelled: {fileName}", "DELETED");
                                return;
                            }

                            dst.Write(buffer, 0, read);
                            copiedBytes += read;

                            int percent = totalBytes > 0 ? (int)((copiedBytes * 100) / totalBytes) : 100;
                            OnProgressChanged?.Invoke($"{actionWord} {fileName} ...", percent, tName, true);
                            Thread.Sleep(40);
                        }
                    }

                    if (isMove) File.Delete(sourcePath);

                    OnProgressChanged?.Invoke($"{(isMove ? "Move" : "Copy")} completed", 100, tName, false);
                    _logger.Log($"{(isMove ? "Move" : "Copy")} completed: {fileName}");
                    onCompleted?.Invoke();
                }
                catch (Exception ex)
                {
                    OnProgressChanged?.Invoke("Transfer failed", 0, tName, false);
                    onError?.Invoke(ex.Message);
                }
            })
            { IsBackground = true, Name = tName };

            thread.Start();
        }

        public void SearchFilesAsync(string rootDir, string keyword, Action<List<FileItemModel>> onCompleted, Action<string> onError)
        {
            string term = keyword.Trim();
            string tName = CreateThreadName();
            _cancelRequested = false;

            Thread thread = new Thread(() =>
            {
                try
                {
                    _logger.Log($"Searching '{term}' in {Path.GetFileName(rootDir)} ...");
                    OnProgressChanged?.Invoke($"Searching '{term}' ...", 35, tName, true);

                    List<FileItemModel> results = new List<FileItemModel>();
                    SearchRecursive(rootDir, term.ToLower(), results);

                    if (_cancelRequested)
                    {
                        OnProgressChanged?.Invoke("Search cancelled", 0, tName, false);
                        _logger.Log("Search cancelled", "DELETED");
                        return;
                    }

                    OnProgressChanged?.Invoke($"Found {results.Count} match(es)", 100, tName, false);
                    _logger.Log($"Search completed: {results.Count} item(s) found");
                    onCompleted?.Invoke(results);
                }
                catch (Exception ex)
                {
                    OnProgressChanged?.Invoke("Search failed", 0, tName, false);
                    onError?.Invoke(ex.Message);
                }
            })
            { IsBackground = true, Name = tName };

            thread.Start();
        }

        private void SearchRecursive(string dir, string lowerTerm, List<FileItemModel> results)
        {
            if (_cancelRequested || results.Count >= 200) return;

            try
            {
                foreach (string subDir in Directory.GetDirectories(dir))
                {
                    if (_cancelRequested) return;
                    DirectoryInfo di = new DirectoryInfo(subDir);
                    if ((di.Attributes & FileAttributes.Hidden) != 0) continue;

                    if (di.Name.ToLower().Contains(lowerTerm))
                    {
                        results.Add(new FileItemModel
                        {
                            DisplayName = $"📁  {di.Name}",
                            Type = "File Folder",
                            SizeText = "-",
                            ModifiedDate = di.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                            FullPath = di.FullName
                        });
                    }
                    SearchRecursive(subDir, lowerTerm, results);
                }

                foreach (string file in Directory.GetFiles(dir))
                {
                    if (_cancelRequested) return;
                    FileInfo fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.Hidden) != 0) continue;

                    if (fi.Name.ToLower().Contains(lowerTerm))
                    {
                        string ext = fi.Extension.TrimStart('.').ToUpper();
                        results.Add(new FileItemModel
                        {
                            DisplayName = $"{FileOperationsManager.GetFileEmoji(ext)}  {fi.Name}",
                            Type = string.IsNullOrEmpty(ext) ? "File" : $"{ext} File",
                            SizeText = FileOperationsManager.FormatSize(fi.Length),
                            ModifiedDate = fi.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                            FullPath = fi.FullName
                        });
                    }
                }
            }
            catch { }
        }
    }
}