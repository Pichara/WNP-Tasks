///File: ClientListener.cs
///Programmer: Rodrigo P Gomes, Brandy Doan
///Date: 2026-02-01
///Description: This class handles all client listening for incoming messages from the server.

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WNP01_Tasks
{
    /// <summary>
    /// ClientListener listens for incoming messages and STOP signal from server.
    /// </summary>
    public class ClientListener
    {
        private readonly IPAddress listenIp;
        private readonly Int32 listenPort;
        private TcpListener listener;
        private Boolean isRunning;
        private readonly Action<String> onMessageReceived;

        /// <summary>
        /// Constructor for ClientListener
        /// </summary>
        public ClientListener(String ip, Int32 port, Action<String> onMessageCallback)
        {
            listenIp = IPAddress.Parse(ip);
            listenPort = port;
            onMessageReceived = onMessageCallback;
            isRunning = false;

            return;
        }

        /// <summary>
        /// Starts the listener to accept incoming client connections
        /// </summary>
        public void Start()
        {
            try
            {
                listener = new TcpListener(listenIp, listenPort);
                listener.Start();
                isRunning = true;

                Thread listenThread = new Thread(ListenLoop);
                listenThread.IsBackground = true;
                listenThread.Start();
            }
            
            catch (Exception ex)
            {
                Console.WriteLine("ClientListener Start failed: " + ex.Message);
                throw;
            }
            return;
        }

        /// <summary>
        /// Stops the listener from accepting incoming client connections
        /// </summary>
        public void Stop()
        {
            isRunning = false;
            if (listener != null)
            {
                listener.Stop();
            }

            return;
        }

        /// <summary>
        /// Main listening loop for incoming client connections
        /// </summary>
        private void ListenLoop()
        {
            while (isRunning)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    HandleClient(client);
                }
                catch (SocketException)
                {
                    isRunning = false;
                }
                catch
                {
                }
            }

            return;
        }

        /// <summary>
        /// Handles an individual client connection
        /// </summary>
        private void HandleClient(TcpClient client)
        {
            NetworkStream stream = null;

            try
            {
                stream = client.GetStream();
                Byte[] buffer = new Byte[1024];
                Int32 bytesRead = stream.Read(buffer, 0, buffer.Length);
                String messageText = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                if (messageText == "STOP")
                {
                    onMessageReceived("STOP");
                }
                else
                {
                    onMessageReceived(messageText);
                }

                String ack = "ACK";
                Byte[] ackBytes = Encoding.UTF8.GetBytes(ack);
                stream.Write(ackBytes, 0, ackBytes.Length);
            }
            catch
            {
            }

            try
            {
                if (stream != null)
                {
                    stream.Close();
                }
            }
            catch
            {
            }

            try
            {
                client.Close();
            }
            catch
            {
            }

            return;
        }
    }
}
