/* 
 * FILE: MessageServer.cs
 * AUTHOR: Rodrigo Pichara, Brandy Doan, Jules Shala
 * DATE: 2026-02-01
 * DESCRIPTION: This class implements a message server that listens for client connections,
 *              receives messages, acknowledges them, forwards them to target clients.
 */

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WDPA07_Server
{
    public class MessageServer
    {
        private string serverIp;
        private int serverPort;

        //handles receiving from a client
        private Thread receiveThread;

        //handles forwarding to another client
        private Thread sendThread;

        //stores clients information
        private static string client1Ip = "";
        private static int client1Port = 0;

        private static string client2Ip = "";
        private static int client2Port = 0;

        private Socket listener;
        private volatile bool isRunning;
        private volatile bool stopTriggered;

        private static readonly object clientsLock = new object();
        private static readonly HashSet<string> knownClients = new HashSet<string>();
        private volatile bool pauseTasks = false;


        private MessageStorage storage;

        public MessageServer(string ip, int port)
        {
            serverIp = ip;
            serverPort = port;

            isRunning = true;
            stopTriggered = false;

            storage = new MessageStorage();
        }

        /// <summary>
        /// This method runs on the listener thread, it waits for clients to connect and creates a thread to read the message.
        /// </summary>
        public void StartListener()
        {

            try
            {
                //convert the ip address from text to actual ip address object
                IPAddress ipAddress = IPAddress.Parse(serverIp);

                //make an endpoint from ip and port
                IPEndPoint endPoint = new IPEndPoint(ipAddress, serverPort);

                //create a server socket
                listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                //attach the server socket to ip and port
                listener.Bind(endPoint);
                //let max 5 client
                listener.Listen(5);

                Logger.Log("SERVER LISTENING ON " + serverIp + ":" + serverPort);

                while (isRunning)
                {
                    Socket clientSocket = null;
                    try
                    {
                        //when a client connects you get a client socket
                        clientSocket = listener.Accept();
                    }
                    catch (SocketException)
                    {
                        continue;
                    }

                    //create a new thread to receive the message from the client
                    receiveThread = new Thread(() => ReceiveMessage(clientSocket));
                    receiveThread.IsBackground = true;
                    receiveThread.Start();
                }
            }
            catch (Exception ex)
            {
                Logger.Log("LISTENER ERROR: " + ex.Message);
            }
        }

        /// <summary>
        /// This method stops the listener from accepting new clients and closes the server socket.
        /// </summary>
        public void Stop()
        {
            isRunning = false;
            stopTriggered = true;

            try
            {
                if (listener != null)
                {
                    listener.Close(); //stop all tasks
                    
                    storage.ResetStorage();
                }

                isRunning = true; stopTriggered = false; //allow to continue to listen to for clients
            }
            catch (Exception ex)
            {
                Logger.Log("STOP ERROR: " + ex.Message);
            }

            return;
        }

        /// <summary>
        /// This method receives the message from a client, it checks the protocol, sends back ACK, and then starts forwarding.
        /// </summary>
        /// <param name="clientSocket"></param>
        private void ReceiveMessage(Socket clientSocket)
        {
            if (pauseTasks) //SOMETHING HERE NEEDS TO BE ADJUSTED... NOT GRACEFUL
            {
                clientSocket.Send(Encoding.UTF8.GetBytes("SERVER BUSY - TRY AGAIN"));
                clientSocket.Close();
                return; //TEMPORARY
            }

            try
            {
                //synchronously read data sent by the client
                byte[] buffer = new byte[1024];
                int bytes = clientSocket.Receive(buffer);

                //convert byte to string
                string messageData = Encoding.UTF8.GetString(buffer, 0, bytes);

                //split the message in three: message and sender ip and sender port
                string[] parts = messageData.Split('|');

                //check if the protocol is true
                bool valid = true;
                string protocolReply = "";

                if (parts.Length != 5)
                {
                    valid = false;
                    protocolReply = "Bad Protocol";
                }
                else
                {
                    protocolReply = "OK";
                }

                if (!valid)
                {
                    clientSocket.Send(Encoding.UTF8.GetBytes(protocolReply));
                    clientSocket.Close();
                }
                else
                {
                    //extract and convert message part
                    string messageText = parts[0];
                    string sourceIp = parts[1];
                    int sourcePort = int.Parse(parts[2]);
                    string destIp = parts[3];
                    int destPort = int.Parse(parts[4]);

                    //store and remember the client
                    StoreClient(sourceIp, sourcePort);
                    RegisterKnownClient(sourceIp, sourcePort);

                    //persist message (this is the "quiet logger" replacement)
                    bool limitReached = false;
                    storage.AppendMessage(
                        "msg=" + messageText + " from " + sourceIp + ":" + sourcePort + " to " + destIp + ":" + destPort,
                        out limitReached);

                    //server needs to acknowledge client 
                    clientSocket.Send(Encoding.UTF8.GetBytes("ACK"));

                    //connection ends after ack
                    clientSocket.Close();

                    if (limitReached && !stopTriggered)
                    {
                        stopTriggered = true;
                        pauseTasks = true;
                        Logger.Log("STORAGE LIMIT REACHED - BROADCAST STOP AND SHUTDOWN");
                        NotifyAllClientsStop();
                        storage.ResetStorage();
                        Logger.Log("STORAGE CLEARED - SERVER RESUMED");
                        
                        pauseTasks = false;
                        stopTriggered = false; 
                        return;
                    }

                    //starts the second request response, passing also the source client info
                    //sendThread = new Thread(() => ForwardMessage(messageText, sourceIp, sourcePort, destIp, destPort));
                    //sendThread.IsBackground = true;
                    //sendThread.Start();
                    Task.Run(() =>
                    {
                        ForwardMessage(messageText, sourceIp, sourcePort, destIp, destPort);
                    });
                }

                return;
            }
            catch (Exception ex)
            {
                Logger.Log("RECEIVE ERROR: " + ex.Message);
            }
        }

        /// <summary>
        /// Saves the client's IP and port so the server knows both users
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        private void StoreClient(string ip, int port)
        {
            //if there is no client one then this is the client one
            if (client1Ip == "")
            {
                client1Ip = ip;
                client1Port = port;
            }
            //if client two is empty then this is client two 
            else if (client2Ip == "" && (ip != client1Ip || port != client1Port))
            {
                client2Ip = ip;
                client2Port = port;
            }
        }

        /// <summary>
        /// Registers a known client for STOP notifications
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        private void RegisterKnownClient(string ip, int port)
        {
            string key = ip + ":" + port;

            lock (clientsLock)
            {
                if (!knownClients.Contains(key))
                {
                    knownClients.Add(key);
                }
            }

            return;
        }

        /// <summary>
        /// Notifies all known clients to stop by sending them the STOP signal
        /// </summary>
        private void NotifyAllClientsStop()
        {
            List<string> snapshot = new List<string>();

            lock (clientsLock)
            {
                foreach (string c in knownClients)
                {
                    snapshot.Add(c);
                }
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                string[] parts = snapshot[i].Split(':');
                if (parts.Length == 2)
                {
                    int port = 0;
                    if (int.TryParse(parts[1], out port))
                    {
                        TrySendStopSignal(parts[0], port);
                    }
                }
            }

            return;
        }
        /// <summary>
        /// Tries to send the STOP signal to a client
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        private void TrySendStopSignal(string ip, int port)
        {
            Socket s = null;

            try
            {
                s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                s.ReceiveTimeout = 2000;
                s.SendTimeout = 2000;

                s.Connect(ip, port);

                Byte[] stopBytes = Encoding.UTF8.GetBytes("STOP");
                s.Send(stopBytes);

                Byte[] buffer = new Byte[1024];
                int bytes = 0;

                try
                {
                    bytes = s.Receive(buffer);
                }
                catch
                {
                    bytes = 0;
                }

                if (bytes > 0)
                {
                    string ack = Encoding.UTF8.GetString(buffer, 0, bytes);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("STOP SIGNAL ERROR to " + ip + ":" + port + " => " + ex.Message);
            }

            try
            {
                if (s != null)
                {
                    s.Close();
                }
            }
            catch (Exception ex)
            {
                Logger.Log("ERROR: " + ex.Message);
            }

            return;
        }

        /// <summary>
        /// Sends the message to the other client and waits for the second client's ACK before closing the connection.
        /// </summary>
        /// <param name="messageText"></param>
        /// <param name="sourceIp"></param>
        /// <param name="sourcePort"></param>
        /// <param name="targetIp"></param>
        /// <param name="targetPort"></param>
        private void ForwardMessage(string messageText, string sourceIp, int sourcePort, string targetIp, int targetPort)
        {
            try
            {
                //Send message to target client
                Socket socketToTarget = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                socketToTarget.Connect(targetIp, targetPort);

                Byte[] data = Encoding.UTF8.GetBytes(messageText);
                socketToTarget.Send(data);

                //Wait for ACK from target client
                Byte[] buffer = new Byte[1024];
                Int32 bytes = socketToTarget.Receive(buffer);
                String ackFromTarget = Encoding.UTF8.GetString(buffer, 0, bytes);

                socketToTarget.Close();

                //Sending delivery confirmation back to source client
                try
                {
                    Socket socketBackToSource = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    socketBackToSource.Connect(sourceIp, sourcePort);

                    //Sending the same message text as confirmation (could be modified to a different confirmation message too) 
                    Byte[] confirmBytes = Encoding.UTF8.GetBytes(messageText);
                    socketBackToSource.Send(confirmBytes);

                    //WAIT FOR ACK FROM SOURCE CLIENT
                    Byte[] srcAckBuffer = new Byte[1024];
                    Int32 srcBytes = socketBackToSource.Receive(srcAckBuffer);
                    String ackFromSource = Encoding.UTF8.GetString(srcAckBuffer, 0, srcBytes);

                    socketBackToSource.Close();
                }
                catch (Exception exBack)
                {
                    Logger.Log("BACK-TO-SOURCE ERROR: " + exBack.Message);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("FORWARD ERROR: " + ex.Message);
            }

            return;
        }
    }
}
