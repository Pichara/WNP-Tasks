/*
 * FILE: MessageStorage.cs
 * AUTHOR: Rodrigo Pichara, Brandy Doan, Jules Shala
 * DATE: 2026-02-01
 * DESCRIPTION: This class stores all messages in a single file and monitors file size.
 * It is thread-safe and is used by MessageServer to persist messages and trigger STOP when needed.
 */

using System;
using System.Configuration;
using System.IO;

namespace WDPA07_Server
{
    public class MessageStorage
    {
        private static readonly object fileLock = new object();

        private string storageFilePath;
        private long maxBytes;

        public MessageStorage()
        {
            storageFilePath = ConfigurationManager.AppSettings["storageFilePath"];
            maxBytes = ReadMaxBytesFromConfig();

            if (string.IsNullOrEmpty(storageFilePath))
            {
                storageFilePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    "MessageStorage.txt");
            }

            EnsureReady();
        }

        public long AppendMessage(string messageLine, out bool limitReached)
        {
            limitReached = false;
            lock (fileLock)
            {
                EnsureReady();

                string entry = string.Format(
                    "{0:yyyy-MM-dd HH:mm:ss} | {1}{2}",
                    DateTime.Now, messageLine, Environment.NewLine);

                using (FileStream stream = new FileStream( //using will automatically close the file stream when finished so other processes can use the file.
                    storageFilePath,
                    FileMode.Append,
                    FileAccess.Write,
                    FileShare.Read))
                using (StreamWriter writer = new StreamWriter(stream))
                {
                    writer.WriteLine(entry);
                }

                // checking file size
                long sizeNow = new FileInfo(storageFilePath).Length;
                if (maxBytes > 0 && sizeNow >= maxBytes)
                {
                    limitReached = true;
                }
            }

            return GetFileSize();
            //try
            //{
            //    lock (fileLock)
            //    {
            //        EnsureReady();

            //        string entry = string.Format(
            //            "{0:yyyy-MM-dd HH:mm:ss} | {1}{2}",
            //            DateTime.Now, messageLine, Environment.NewLine);

            //        File.AppendAllText(storageFilePath, entry);

            //        FileInfo info = new FileInfo(storageFilePath);
            //        long sizeNow = info.Length;

            //        if (maxBytes > 0 && sizeNow >= maxBytes)
            //        {
            //            limitReached = true;
            //        }

            //        return sizeNow;
            //    }
            //}
            //catch
            //{
            //    return 0;
            //}
        }

        public long GetFileSize()
        {
            try
            {
                lock (fileLock)
                {
                    FileInfo info = new FileInfo(storageFilePath);
                    if (!info.Exists)
                    {
                        return 0;
                    }
                    return info.Length;
                }
            }
            catch
            {
                return 0;
            }
        }

        private void EnsureReady()
        {
            try
            {
                string directory = Path.GetDirectoryName(storageFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (!File.Exists(storageFilePath))
                {
                    using (File.Create(storageFilePath)) { }
                }
            }
            catch
            {
            }

            return;
        }

        private long ReadMaxBytesFromConfig()
        {
            try
            {
                string raw = ConfigurationManager.AppSettings["maxStorageBytes"];
                if (string.IsNullOrEmpty(raw))
                {
                    return 0;
                }

                long parsed = 0;
                if (long.TryParse(raw, out parsed))
                {
                    return parsed;
                }
            }
            catch
            {
            }

            return 0;
        }

        public void ResetStorage()
        {
            
            // Clear the file content
            try
            {
                using (FileStream stream = new FileStream(
                    storageFilePath,
                    FileMode.Create,   // over writes the file to clear it
                    FileAccess.Write,
                    FileShare.Read))
                {
                    //empty block to overwrite the file
                }
            }
            catch (Exception ex)
            {
                Logger.Log("RESET ERROR: " + ex.Message);
            }
        }
    }
}
