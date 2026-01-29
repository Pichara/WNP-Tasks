///File: ClientListener.cs
///Programmer: Rodrigo P Gomes
///Date: 2025-11-26
///Description: This class handles all client listening for incoming messages from the server.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace WDPA07_Client
{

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
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <param name="onMessageCallback"></param>
        public ClientListener(String ip, Int32 port, Action<String> onMessageCallback)
        {
            listenIp = IPAddress.Parse(ip);
            listenPort = port;
            onMessageReceived = onMessageCallback;
            isRunning = false;
        }

        /// <summary>
        /// Starts the listener to accept incoming client connections
        /// </summary>
        public void Start()
        {
            //Initialize and start the TcpListener
            listener = new TcpListener(listenIp, listenPort);
            listener.Start();
            isRunning = true;

            Thread listenThread = new Thread(ListenLoop);
            listenThread.IsBackground = true; 
            listenThread.Start();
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
        }

        /// <summary>
        /// Main listening loop for incoming client connections
        /// </summary>
        private void ListenLoop()
        {
            while (isRunning)
            {
                //Accept incoming client connection
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    HandleClient(client);
                }
                catch (SocketException ex)
                {
                    isRunning = false;
                    //Logger.Log(ex.ToString());
                }
            }
        }

        /// <summary>
        /// Handles an individual client connection
        /// </summary>
        /// <param name="client"></param>
        private void HandleClient(TcpClient client)
        {
            //Read the message from the client
            NetworkStream stream = client.GetStream();
            Byte[] buffer = new Byte[1024];
            Int32 bytesRead = stream.Read(buffer, 0, buffer.Length);
            String messageText = Encoding.UTF8.GetString(buffer, 0, bytesRead);

            if (messageText == "STOP") 
            {
                //callback to main window to process the received message
                onMessageReceived("SERVER SIGNAL: STOP RECEIVED. CLIENT STOPPING LISTENER.");

                //Sending the ACK back to the sender (need to refactor it)
                String stopAck = "ACK";
                Byte[] stopAckBytes = Encoding.UTF8.GetBytes(stopAck);
                stream.Write(stopAckBytes, 0, stopAckBytes.Length);

                stream.Close();
                client.Close();

                Stop();
                return;
            }

            //callback to main window to process the received message
            onMessageReceived(messageText);

            //Sending the ACK back to the sender (need to refactor it)
            String ack = "ACK";
            Byte[] ackBytes = Encoding.UTF8.GetBytes(ack);
            stream.Write(ackBytes, 0, ackBytes.Length);

            stream.Close();
            client.Close();
        }
    }
}
