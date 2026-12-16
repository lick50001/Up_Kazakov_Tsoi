using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;

namespace AttendanceDesktop.Context
{
    public class LogEntry
    {
        public string Time { get; set; }
        public string Category { get; set; }
        public string Message { get; set; }
    }

    public static class ActionLogger
    {
        private static readonly string LogFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "desktop_logs.txt");

        public static ObservableCollection<LogEntry> Entries { get; private set; }

        static ActionLogger()
        {
            Entries = new ObservableCollection<LogEntry>();
        }

        public static void Add(string category, string message)
        {
            LogEntry entry = new LogEntry
            {
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Category = category,
                Message = message
            };

            try
            {
                string line = string.Format("[{0:yyyy-MM-dd} {1}] [{2}] {3}{4}",
                    DateTime.Now, entry.Time, entry.Category, entry.Message, Environment.NewLine);
                File.AppendAllText(LogFilePath, line, Encoding.UTF8);
            }
            catch
            {
            }

            if (Application.Current != null && Application.Current.Dispatcher != null)
            {
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    Entries.Insert(0, entry);
                }
                else
                {
                    Application.Current.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        Entries.Insert(0, entry);
                    }));
                }
            }
            else
            {
                Entries.Insert(0, entry);
            }
        }

        public static void Clear()
        {
            if (Application.Current != null && Application.Current.Dispatcher != null)
            {
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    Entries.Clear();
                }
                else
                {
                    Application.Current.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        Entries.Clear();
                    }));
                }
            }
            else
            {
                Entries.Clear();
            }
        }
    }
}