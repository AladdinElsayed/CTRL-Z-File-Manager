using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace File_Manager
{
    public class FileItemModel
    {
        public string DisplayName { get; set; }
        public string Type { get; set; }
        public string SizeText { get; set; }
        public string ModifiedDate { get; set; }
        public string FullPath { get; set; }
    }

    public class FileDetailsModel
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public string SizeText { get; set; }
        public string FullPath { get; set; }
        public string ModifiedDate { get; set; }
        public string CreatedDate { get; set; }
        public string Attributes { get; set; }
        public string ExtensionBadge { get; set; }
        public bool IsFolder { get; set; }
    }

    public class FileOperationsManager
    {
        public List<FileItemModel> GetDrives()
        {
            List<FileItemModel> list = new List<FileItemModel>();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady) continue;
                double totalGB = drive.TotalSize / (1024.0 * 1024 * 1024);
                double freeGB = drive.TotalFreeSpace / (1024.0 * 1024 * 1024);

                list.Add(new FileItemModel
                {
                    DisplayName = $"💾  {drive.Name} ({drive.VolumeLabel})",
                    Type = $"Local Disk ({drive.DriveFormat})",
                    SizeText = $"{freeGB:F1} GB free / {totalGB:F0} GB",
                    ModifiedDate = "System Drive",
                    FullPath = drive.RootDirectory.FullName
                });
            }
            return list;
        }

        public List<FileItemModel> GetDirectoryItems(string folderPath)
        {
            List<FileItemModel> items = new List<FileItemModel>();

            foreach (string dir in Directory.GetDirectories(folderPath))
            {
                try
                {
                    DirectoryInfo di = new DirectoryInfo(dir);
                    if ((di.Attributes & FileAttributes.Hidden) != 0) continue;

                    items.Add(new FileItemModel
                    {
                        DisplayName = $"📁  {di.Name}",
                        Type = "File Folder",
                        SizeText = "-",
                        ModifiedDate = di.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                        FullPath = di.FullName
                    });
                }
                catch { }
            }

            foreach (string file in Directory.GetFiles(folderPath))
            {
                try
                {
                    FileInfo fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.Hidden) != 0) continue;

                    string ext = fi.Extension.TrimStart('.').ToUpper();
                    items.Add(new FileItemModel
                    {
                        DisplayName = $"{GetFileEmoji(ext)}  {fi.Name}",
                        Type = string.IsNullOrEmpty(ext) ? "File" : $"{ext} File",
                        SizeText = FormatSize(fi.Length),
                        ModifiedDate = fi.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                        FullPath = fi.FullName
                    });
                }
                catch { }
            }

            return items;
        }

        public void CreateFile(string folderPath, string fileName)
        {
            string fullPath = Path.Combine(folderPath, fileName.Trim());
            if (File.Exists(fullPath))
                throw new IOException("A file with this name already exists.");

            File.WriteAllText(fullPath, "");
        }

        public void CreateFolder(string folderPath, string folderName)
        {
            string fullPath = Path.Combine(folderPath, folderName.Trim());
            if (Directory.Exists(fullPath))
                throw new IOException("A folder with this name already exists.");

            Directory.CreateDirectory(fullPath);
        }

        public void DeleteItem(string targetPath)
        {
            if (File.Exists(targetPath))
                File.Delete(targetPath);
            else if (Directory.Exists(targetPath))
                Directory.Delete(targetPath, true);
        }

        public void OpenFileWithDefaultApp(string filePath)
        {
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
        }

        public FileDetailsModel GetItemDetails(string fullPath)
        {
            if (Directory.Exists(fullPath))
            {
                DirectoryInfo di = new DirectoryInfo(fullPath);
                return new FileDetailsModel
                {
                    Name = di.Name,
                    Type = "File Folder",
                    SizeText = "-",
                    FullPath = di.FullName,
                    ModifiedDate = di.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                    CreatedDate = di.CreationTime.ToString("MM/dd/yyyy hh:mm tt"),
                    Attributes = di.Attributes.ToString(),
                    ExtensionBadge = "DIR",
                    IsFolder = true
                };
            }

            if (File.Exists(fullPath))
            {
                FileInfo fi = new FileInfo(fullPath);
                string ext = fi.Extension.TrimStart('.').ToUpper();
                return new FileDetailsModel
                {
                    Name = fi.Name,
                    Type = string.IsNullOrEmpty(ext) ? "File" : $"{ext} Document",
                    SizeText = $"{FormatSize(fi.Length)} ({fi.Length:N0} bytes)",
                    FullPath = fi.FullName,
                    ModifiedDate = fi.LastWriteTime.ToString("MM/dd/yyyy hh:mm tt"),
                    CreatedDate = fi.CreationTime.ToString("MM/dd/yyyy hh:mm tt"),
                    Attributes = fi.Attributes.ToString(),
                    ExtensionBadge = string.IsNullOrEmpty(ext) ? "FILE" : ext,
                    IsFolder = false
                };
            }

            return null;
        }

        public int GetDriveUsedPercent(string path, out string formattedSummary)
        {
            formattedSummary = "N/A";
            try
            {
                string root = Path.GetPathRoot(path);
                if (string.IsNullOrEmpty(root)) return 0;

                DriveInfo drive = new DriveInfo(root);
                if (!drive.IsReady) return 0;

                double totalGB = drive.TotalSize / (1024.0 * 1024 * 1024);
                double usedGB = (drive.TotalSize - drive.TotalFreeSpace) / (1024.0 * 1024 * 1024);
                int percent = (int)Math.Round((usedGB / totalGB) * 100);

                formattedSummary = $"{percent}% ({usedGB:F0} GB / {totalGB:F0} GB)";
                return percent;
            }
            catch
            {
                return 0;
            }
        }

        public static string FormatSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{Math.Max(1, bytes / 1024)} KB";
            if (bytes < 1024L * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
            return $"{bytes / (1024.0 * 1024 * 1024):F2} GB";
        }

        public static string GetFileEmoji(string ext)
        {
            switch (ext)
            {
                case "TXT": case "LOG": case "MD": return "📄";
                case "PNG": case "JPG": case "JPEG": case "GIF": return "🖼️";
                case "DOC": case "DOCX": case "PDF": return "📘";
                case "ZIP": case "RAR": case "7Z": return "🗜️";
                case "MP3": case "WAV": return "🎵";
                case "MP4": case "MKV": return "🎬";
                default: return "📄";
            }
        }
    }
}