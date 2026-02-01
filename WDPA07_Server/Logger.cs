/* 
 * FILE: Logger.cs
 * AUTHOR: Rodrigo Pichara, Brandy Doan, Jules Shala
 * DATE: 2026-02-01
 * DESCRIPTION: This class will handle logging messages to a file with timestamps.
 */
using System;
using System.Configuration;
using System.IO;

namespace WDPA07_Server
{
    public static class Logger
    {
        private static readonly string logFilePath =
            ConfigurationManager.AppSettings["logFilePath"];

        public static void Log(string message)
        {
            try
            {
                // Ensure directory exists
                string directory = Path.GetDirectoryName(logFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Ensure file exists
                if (!File.Exists(logFilePath))
                {
                    using (File.Create(logFilePath)) { }
                }

                // Build log entry
                string logEntry =
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  |  {message}{Environment.NewLine}";

                // Append to file
                File.AppendAllText(logFilePath, logEntry);
            }
            catch (Exception ex)
            {
                // In case logging fails, fallback to last resort:
                // write to default Windows temp folder
                string fallback = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ServerLog_Fallback.txt");

                File.AppendAllText(fallback,$"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  |  LOGGING FAILED: {ex.Message}{Environment.NewLine}");
            }
        }
    }
}
