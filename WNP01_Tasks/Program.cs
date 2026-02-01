///File: Program.cs
<<<<<<< HEAD
///Programmer: Rodrigo P Gomes
///Date: 2026-01-31
=======
///Programmer: Rodrigo Gomes, Jules Shala, Brandy Doan
///Date: 2026-02-01
>>>>>>> e1089a9 (1. fixed ungraceful stop)
///Description: Console-based client. Reads config for IP/ports/message/filePath.
///Asks number of client threads in console, sends messages to server until STOP.
///Also monitors the message storage file to compute messages per second.

using System;
using System.Configuration;
using System.IO;
using System.Net.Sockets;
using System.Threading;

namespace WNP01_Tasks
{
    /// <summary>
    /// Program entry for console client runner.
    /// </summary>
    public class Program
    {
        private static volatile Boolean stopAll;
        private static Int64 fileMessagesPerSecond;

        /// <summary>
        /// Entry point.
        /// </summary>
        public static void Main(String[] args)
        {
            stopAll = false;
            fileMessagesPerSecond = 0;

            Boolean canRun = true;
            String errorText = "";

            String clientName = ConfigurationManager.AppSettings["clientName"];
            String clientIp = ConfigurationManager.AppSettings["ipAddress"];
            String clientPortText = ConfigurationManager.AppSettings["portNumber"];
            String serverIp = ConfigurationManager.AppSettings["serverIpAddress"];
            String serverPortText = ConfigurationManager.AppSettings["serverPortNumber"];

<<<<<<< HEAD
            String messageText = ConfigurationManager.AppSettings["messageText"];
=======
            //String messageText = ConfigurationManager.AppSettings["messageText"];
>>>>>>> e1089a9 (1. fixed ungraceful stop)
            String messageFilePath = ConfigurationManager.AppSettings["messageFilePath"];

            Int32 clientPort = 0;
            Int32 serverPort = 0;

            if (String.IsNullOrEmpty(clientIp))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: ipAddress" + Environment.NewLine;
            }

            if (String.IsNullOrEmpty(clientPortText))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: portNumber" + Environment.NewLine;
            }
            else
            {
                if (!Int32.TryParse(clientPortText, out clientPort))
                {
                    canRun = false;
                    errorText = errorText + "Invalid App.config value for portNumber: " + clientPortText + Environment.NewLine;
                }
            }

            if (String.IsNullOrEmpty(serverIp))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: serverIpAddress" + Environment.NewLine;
            }

            if (String.IsNullOrEmpty(serverPortText))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: serverPortNumber" + Environment.NewLine;
            }
            else
            {
                if (!Int32.TryParse(serverPortText, out serverPort))
                {
                    canRun = false;
                    errorText = errorText + "Invalid App.config value for serverPortNumber: " + serverPortText + Environment.NewLine;
                }
            }

<<<<<<< HEAD
            if (String.IsNullOrEmpty(messageText))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: messageText" + Environment.NewLine;
            }
=======
            //if (String.IsNullOrEmpty(messageText))
            //{
            //    canRun = false;
            //    errorText = errorText + "Missing App.config key: messageText" + Environment.NewLine;
            //}
>>>>>>> e1089a9 (1. fixed ungraceful stop)

            if (String.IsNullOrEmpty(messageFilePath))
            {
                canRun = false;
                errorText = errorText + "Missing App.config key: messageFilePath" + Environment.NewLine;
            }

            ClientListener listener = null;
            Thread monitorThread = null;
            Thread[] sendThreads = null;

            if (!canRun)
            {
                Console.WriteLine("CONFIG ERROR(S):");
                Console.WriteLine(errorText);
                Console.WriteLine("Fix App.config and run again.");
                stopAll = true;
            }
            else
            {
<<<<<<< HEAD
=======
                String messageText = ReadMsg();
>>>>>>> e1089a9 (1. fixed ungraceful stop)
                Int32 threadCount = ReadThreadCountFromConsole();

                listener = new ClientListener(clientIp, clientPort, OnMessageReceived);
                listener.Start();

                monitorThread = new Thread(() => MonitorFileRate(messageFilePath));
                monitorThread.IsBackground = true;
                monitorThread.Start();

                sendThreads = new Thread[threadCount];

                Int32 i = 0;
                while (i < threadCount)
                {
                    Int32 indexCopy = i;

                    Thread t = new Thread(() => SendLoop(indexCopy, serverIp, serverPort, clientIp, clientPort, messageText, clientName));
                    t.IsBackground = true;
                    sendThreads[i] = t;
                    sendThreads[i].Start();

                    i++;
                }

                while (!stopAll)
                {
                    Int64 rate = Interlocked.Read(ref fileMessagesPerSecond);
                    Console.Write("\rFile msgs/sec: " + rate + "    ");
                    Thread.Sleep(200);
                }

                try
                {
                    if (listener != null)
                    {
                        listener.Stop();
                    }
                }
                catch
                {
                }

                Console.WriteLine();
                Console.WriteLine("STOP received, client shutting down");
            }

            return;
        }

        /// <summary>
        /// Reads the number of client threads from the console.
        /// </summary>
        private static Int32 ReadThreadCountFromConsole()
        {
            Int32 count = 1;

            Console.Write("Number of client threads: ");
            String input = Console.ReadLine();

            if (!String.IsNullOrEmpty(input))
            {
                Int32 parsed = 0;
                if (Int32.TryParse(input, out parsed))
                {
                    if (parsed > 0)
                    {
                        count = parsed;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Callback for incoming messages. Stops all threads when STOP arrives.
        /// </summary>
        private static void OnMessageReceived(String msg)
        {
            if (msg == "STOP")
            {
                stopAll = true;
            }

            return;
        }

        /// <summary>
        /// Sender loop used by each client thread. Sends the same message to the server until STOP.
        /// Dest is set to the same client listener so the server can forward back if needed.
        /// </summary>
        private static void SendLoop(
            Int32 threadIndex,
            String serverIp,
            Int32 serverPort,
            String clientIp,
            Int32 clientPort,
            String messageText,
            String clientName)
        {
            ClientSender sender = new ClientSender();

            while (!stopAll)
            {
                try
                {
                    String finalMessage = messageText;

                    if (!String.IsNullOrEmpty(clientName))
                    {
                        finalMessage = clientName + ": " + messageText;
                    }

                    MessageProtocol protocol = new MessageProtocol();
                    protocol.Words = finalMessage;
                    protocol.SourceIp = clientIp;
                    protocol.SourcePort = clientPort;

                    protocol.DestIp = clientIp;
                    protocol.DestPort = clientPort;

                    protocol.ServerIp = serverIp;
                    protocol.ServerPort = serverPort;

                    sender.SendMessageToServer(protocol);
                }
                catch (SocketException)
                {
                }
                catch
                {
                }
            }

            return;
        }

<<<<<<< HEAD
=======
        private static string ReadMsg()
        {
            Console.Write("Message to be written: ");
            String input = Console.ReadLine();

            if (!String.IsNullOrEmpty(input))
            {
                
            }

            return input;
        }

>>>>>>> e1089a9 (1. fixed ungraceful stop)
        /// <summary>
        /// Monitors the message storage file and computes new messages per second by counting newlines.
        /// File is read with FileShare.ReadWrite to allow server to keep writing.
        /// </summary>
        private static void MonitorFileRate(String filePath)
        {
            Int64 lastPosition = 0;

            while (!stopAll)
            {
                Int64 thisSecondCount = 0;

                try
                {
                    if (File.Exists(filePath))
                    {
                        using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            if (lastPosition > fs.Length)
                            {
                                lastPosition = 0;
                            }

                            fs.Seek(lastPosition, SeekOrigin.Begin);

                            Byte[] buffer = new Byte[8192];
                            Int32 bytesRead = 0;

                            do
                            {
                                bytesRead = fs.Read(buffer, 0, buffer.Length);

                                Int32 i = 0;
                                while (i < bytesRead)
                                {
                                    if (buffer[i] == (Byte)'\n')
                                    {
                                        thisSecondCount++;
                                    }
                                    i++;
                                }
                            }
                            while (bytesRead > 0);

                            lastPosition = fs.Position;
                        }
                    }
                }
                catch
                {
                }

                Interlocked.Exchange(ref fileMessagesPerSecond, thisSecondCount);
                Thread.Sleep(1000);
            }

            return;
        }
    }
}
