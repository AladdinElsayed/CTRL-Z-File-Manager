using System;
using System.Drawing;
using System.Threading;

namespace File_Manager
{
    public class SyncLogger
    {
        private readonly Mutex _mutex = new Mutex();

        public int OperationsCount { get; private set; }
        public int CreatedCount { get; private set; }
        public int DeletedCount { get; private set; }
        public int OpenedCount { get; private set; }

        public event Action<string, string, Color> OnNewLogAdded;
        public event Action<string> OnStatsUpdated;

        public void Log(string message, string category = "GENERAL")
        {
            string threadName = Thread.CurrentThread.Name ?? $"Thread-{Thread.CurrentThread.ManagedThreadId}";
            string time = DateTime.Now.ToString("hh:mm:ss tt");

            _mutex.WaitOne();
            try
            {
                OperationsCount++;
                if (category == "CREATED") CreatedCount++;
                else if (category == "DELETED") DeletedCount++;
                else if (category == "OPENED") OpenedCount++;

                Color logColor = Color.FromArgb(30, 41, 59);
                if (category == "DELETED") logColor = Color.FromArgb(220, 38, 38);
                else if (category == "CREATED") logColor = Color.FromArgb(22, 163, 74);

                string summary = $"📊 Operations: {OperationsCount}  |  Created: {CreatedCount}  |  Deleted: {DeletedCount}  |  Opened: {OpenedCount}";

                OnStatsUpdated?.Invoke(summary);
                OnNewLogAdded?.Invoke($"[{time}] [{threadName}]", message, logColor);
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }

        public void ClearSafely(Action clearUiAction)
        {
            _mutex.WaitOne();
            try
            {
                clearUiAction?.Invoke();
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }
    }
}