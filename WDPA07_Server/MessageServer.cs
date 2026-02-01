/* 
 * FILE: MessageServer.cs
 * AUTHOR: Rodrigo Pichara
 * DATE: 2025-11-27
 * DESCRIPTION: This class implements a message server that listens for client connections,
 *              receives messages, acknowledges them, forwards them to target clients.
 */

using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;

namespace WDPA07_Server
{
    public class MessageServer
    {
        private string serverIp;
        private int serverPort;

        //handles recieving from a client
        private Thread receiveThread;

        //handles forwarding to another client
        private Thread sendThread;

        //stores clients informationn
        private static string client1Ip = "";
        private static int client1Port = 0;

        private static string client2Ip = "";
        private static int client2Port = 0;

        private Socket listener;
        private volatile bool isRunning;
        private volatile bool stopTriggered;

        private static readonly object clientsLock = new object();
        private static readonly HashSet<string> knownClients = new HashSet<string>();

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
                //convert the ip address from text to actual ipaddress object
                IPAddress ipAddress = IPAddress.Parse(serverIp);

                //make an endpoint from ip and port
                IPEndPoint endPoint = new IPEndPoint(ipAddress, serverPort);

                //creat a server socket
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
                        //when a clint conncets you get a client socket
                        clientSocket = listener.Accept();
                    }
                    catch (SocketException)
                    {
                        break;
                    }

                    //creat a new thread to recive the meessage from that client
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

            try
            {
                if (listener != null)
                {
<<<<<<< Updated upstream
                    listener.Close();
=======
                    storage.ResetStorage();
>>>>>>> Stashed changes
                }
            }
            catch
            {
            }

            return;
        }

        /// <summary>
        /// This method receives the message from a client, it checks the protocol, sends back ACK, and then starts forwarding.
        /// </summary>
        /// <param name="clientSocket"></param>
        private void ReceiveMessage(Socket clientSocket)
        {
            try
            {
<<<<<<< Updated upstream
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
=======
                // Se pausado, responde e sai
                if (pauseCts.IsCancellationRequested)
                {
                    byte[] busy = Encoding.UTF8.GetBytes("SERVER BUSY - TRY AGAIN");
                    await clientSocket.SendAsync(new ArraySegment<byte>(busy), SocketFlags.None);
                    return;
>>>>>>> Stashed changes
                }

                if (!valid)
                {
                    clientSocket.Send(Encoding.UTF8.GetBytes(protocolReply));
                    clientSocket.Close();
                }
                else
                {
<<<<<<< Updated upstream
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

                    //server need to acknowlege client 
                    clientSocket.Send(Encoding.UTF8.GetBytes("ACK"));

                    //connection ends after ack
                    clientSocket.Close();

                    if (limitReached && !stopTriggered)
                    {
                        stopTriggered = true;
                        Logger.Log("STORAGE LIMIT REACHED - BROADCAST STOP AND SHUTDOWN");
                        NotifyAllClientsStop();
                        Stop();
                        return;
                    }

                    //starts the second request response, passing also the source client info
                    sendThread = new Thread(() => ForwardMessage(messageText, sourceIp, sourcePort, destIp, destPort));
                    sendThread.IsBackground = true;
                    sendThread.Start();
                }

                return;
            }
            catch (Exception ex)
=======
                    using (NetworkStream stream = new NetworkStream(clientSocket, false))
                    {
                        byte[] buffer = new byte[1024];
                        int bytes = await stream.ReadAsync(buffer, 0, buffer.Length, pauseCts.Token);

                        if (bytes == 0)
                            return;

                        string messageData = Encoding.UTF8.GetString(buffer, 0, bytes);

                        string[] parts = messageData.Split('|');
                        if (parts.Length != 5)
                        {
                            byte[] bad = Encoding.UTF8.GetBytes("Bad Protocol");
                            await stream.WriteAsync(bad, 0, bad.Length);
                            return;
                        }

                        string messageText = parts[0];
                        string sourceIp = parts[1];
                        int sourcePort = int.Parse(parts[2]);
                        string destIp = parts[3];
                        int destPort = int.Parse(parts[4]);

                        StoreClient(sourceIp, sourcePort);
                        RegisterKnownClient(sourceIp, sourcePort);

                        bool limitReached = false;
                        storage.AppendMessage(
                            "msg=" + messageText + " from " + sourceIp + ":" + sourcePort + " to " + destIp + ":" + destPort,
                            out limitReached);

                        byte[] ack = Encoding.UTF8.GetBytes("ACK");
                        await stream.WriteAsync(ack, 0, ack.Length);

                        if (limitReached && !stopTriggered)
                        {
                            await PauseAsync();
                            return;
                        }
                    }

                    Interlocked.Increment(ref activeTasks);

                    await Task.Run(async () =>
                    {
                        try
                        {
                            await ForwardMessage(
                                /* message */ messageText: "", /* dummy init: será preenchido no escopo acima */
                                sourceIp: "", sourcePort: 0, targetIp: "", targetPort: 0, token: pauseCts.Token);
                        }
                        finally
                        {
                            Interlocked.Decrement(ref activeTasks);
                        }
                    });
                }
                catch (OperationCanceledException)
                {
                    //paused
                }
                catch (Exception ex)
                {
                    Logger.Log("RECEIVE ERROR: " + ex.Message);
                }
            }
        }


        private async Task PauseAsync()
        {
            stopTriggered = true;
            Logger.Log("STORAGE LIMIT REACHED - BROADCAST STOP AND SHUTDOWN");
            NotifyAllClientsStop();

            //Ensure that all tasks are finished before clearing or there will be issues
            while (Volatile.Read(ref activeTasks) > 0)
>>>>>>> Stashed changes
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
            catch
            {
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
<<<<<<< Updated upstream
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
=======
                using (TcpClient targetClient = new TcpClient())
>>>>>>> Stashed changes
                {
                    Socket socketBackToSource = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    socketBackToSource.Connect(sourceIp, sourcePort);

<<<<<<< Updated upstream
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
=======
                    using (CancellationTokenRegistration reg =
                           token.Register(delegate { try { targetClient.Close(); } catch { } }))
                    {
                        await targetClient.ConnectAsync(targetIp, targetPort);
                    }

                    token.ThrowIfCancellationRequested();

                    using (NetworkStream stream = targetClient.GetStream())
                    {
                        byte[] data = Encoding.UTF8.GetBytes(messageText);
                        await stream.WriteAsync(data, 0, data.Length, token);

                        byte[] buffer = new byte[1024];
                        int bytes = await stream.ReadAsync(buffer, 0, buffer.Length, token);

                        string ackFromTarget = Encoding.UTF8.GetString(buffer, 0, bytes);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                //ignore
            }
            catch (IOException ioex)
            {
                Logger.Log("FORWARD IO ERROR: " + ioex.Message);
            }
            catch (SocketException sex)
            {
                Logger.Log("FORWARD SOCKET ERROR: " + sex.Message);
>>>>>>> Stashed changes
            }
            catch (Exception ex)
            {
                Logger.Log("FORWARD ERROR: " + ex.Message);
            }
        }
<<<<<<< Updated upstream
=======

        /// <summary>
        /// Connects to a socket with a timeout, maybe we can still use it later
        /// </summary>
        /// <param name="socket"></param>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <param name="timeout"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        private async Task ConnectTimeoutAsync(Socket socket, string ip, int port, int timeout, CancellationToken token)
        {
            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                linked.CancelAfter(timeout);

                using (CancellationTokenRegistration reg =
                       linked.Token.Register(delegate { try { socket.Close(); } catch { } }))
                {
                    await Task.Factory.FromAsync(
                        socket.BeginConnect, socket.EndConnect, ip, port, state: null);
                }
            }
        }
>>>>>>> Stashed changes
    }
}


