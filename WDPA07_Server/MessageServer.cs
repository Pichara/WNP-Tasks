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
        static int activeTasks = 0; //task count
        private CancellationTokenSource pauseCts = new CancellationTokenSource(); //server pause token
        private readonly Semaphore forwardSemaphore = new Semaphore(5, 5);        //limit/lock for forwarding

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

                    Task.Run(() => ReceiveMessage(clientSocket));

                }
            }
            catch (Exception ex)
            {
                Logger.Log("LISTENER ERROR: " + ex.Message);
            }
            return;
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
        private async Task ReceiveMessage(Socket clientSocket)
        {
            bool doWork = true; // controls whether the main logic runs

            using (clientSocket)
            using (NetworkStream stream = new NetworkStream(clientSocket, ownsSocket: false))
            {
                // If paused, reject immediately
                if (pauseCts.IsCancellationRequested)
                {
                    byte[] msg = Encoding.UTF8.GetBytes("SERVER BUSY - TRY AGAIN");
                    await stream.WriteAsync(msg, 0, msg.Length, pauseCts.Token);
                    doWork = false; // skip the rest of the method
                }

                if (doWork)
                {
                    try
                    {
                        byte[] buffer = new byte[1024];
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, pauseCts.Token);

                        bool validProtocol = true;

                        // if nothing read, skip the rest
                        if (bytesRead == 0)
                        {
                            validProtocol = false;
                        }

                        string messageData = "";
                        string[] parts = new string[0];

                        if (validProtocol)
                        {
                            messageData = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                            parts = messageData.Split('|');

                            if (parts.Length != 5)
                                validProtocol = false;
                        }

                        if (!validProtocol)
                        {
                            byte[] badMsg = Encoding.UTF8.GetBytes("Bad Protocol");
                            await stream.WriteAsync(badMsg, 0, badMsg.Length, pauseCts.Token);
                            doWork = false; // skip rest
                        }

                        if (doWork)
                        {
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

                            // Acknowledge client
                            byte[] ack = Encoding.UTF8.GetBytes("ACK");
                            await stream.WriteAsync(ack, 0, ack.Length, pauseCts.Token);

                            if (limitReached && !stopTriggered)
                            {
                                await PauseAsync(); // pauses server, cancels tasks
                                doWork = false; // skip forwarding
                            }

                            if (doWork)
                            {
                                Interlocked.Increment(ref activeTasks);

                                try
                                {
                                    await ForwardMessage(messageText, sourceIp, sourcePort, destIp, destPort, pauseCts.Token);
                                }
                                finally
                                {
                                    Interlocked.Decrement(ref activeTasks);
                                }
                            }
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // when paused or reset do nothing
                    }
                    catch (Exception ex)
                    {
                        Logger.Log("RECEIVE ERROR: " + ex.Message);
                    }
                }
                return;
            }
        }

        /// <summary>
        /// PauseAsync():
        /// Pauses local tasks to notify all clients about stop, and waits for tasks to finish before clearing storage.
        /// </summary>
        private async Task PauseAsync()
        {
            stopTriggered = true;
            Logger.Log("STORAGE LIMIT REACHED - BROADCAST STOP AND SHUTDOWN");
            NotifyAllClientsStop();

            //Ensure that all tasks are finished before clearing or there will be issues
            while (Volatile.Read(ref activeTasks) > 0)
            {
                await Task.Delay(60);
            }

            storage.ResetStorage();
            stopTriggered = false;
            Logger.Log("STORAGE CLEARED - SERVER READY FOR CLIENTS");

            return;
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
        private async Task ForwardMessage(string messageText, string sourceIp, int sourcePort, string targetIp, int targetPort, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                return;
            }
            const int maxConnect = 3;
            const int delayAttempts = 250; // milliseconds

            try
            {
                forwardSemaphore.WaitOne();

                for (int connecter = 1; connecter <= maxConnect; connecter++)
                {
                    try
                    {

                        //Connect to target client, new tcpclient to avoid reusing socket
                        using (TcpClient targetClient = new TcpClient())
                        {
                            targetClient.ReceiveTimeout = 2000;
                            targetClient.SendTimeout = 2000;

                        
                            // token can close client while connecting
                            await targetClient.ConnectAsync(targetIp, targetPort);

                            //using (token.Register(() => targetClient.Close()))
                            //{
                            //    await targetClient.ConnectAsync(targetIp, targetPort);
                            //}

                            token.ThrowIfCancellationRequested();

                            using (NetworkStream stream = targetClient.GetStream())
                            {
                                byte[] data = Encoding.UTF8.GetBytes(messageText);
                                await stream.WriteAsync(data, 0, data.Length, token);

                                byte[] buffer = new byte[1024];
                                int bytes = await stream.ReadAsync(buffer, 0, buffer.Length, token);

                                string ackFromTarget = bytes > 0 ? Encoding.UTF8.GetString(buffer, 0, bytes) : string.Empty;
                            }
                        }

                        // success, exit
                        break;
                    }
                    catch (SocketException sx)
                    {
                        Logger.Log($"FORWARD SOCKET ERROR (attempt {connecter}) to {targetIp}:{targetPort} => {sx.SocketErrorCode} : {sx.Message}");
                        if (connecter < maxConnect)
                        { 
                        await Task.Delay(delayAttempts, token);
                        continue;
                        }
                        throw;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // do nothing if pause/reset
            }
            catch (SocketException exx)
            {
                Logger.Log("FORWARD SOCKET ERROR: " + exx.Message);
                throw;
            }
            catch (Exception ex)
            {
                Logger.Log("FORWARD ERROR: " + ex.Message);
            }
            finally
            {
                forwardSemaphore.Release();
            }
            return;
        }
        
        /// <summary>
        /// Allows for the server to connect to the client asynchronously. Times out after a period of time and throws an exception
        /// </summary>
        /// <param name="socket"></param>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <param name="timeout"></param>
        /// <param name="token"></param>
        private async Task ConnectTimeoutAsync(Socket socket, string ip, int port, int timeout, CancellationToken token)
        {
            Task connectTask = socket.ConnectAsync(ip, port);

            Task finishedTask = await Task.WhenAny(connectTask, Task.Delay(timeout, token));

            if (finishedTask != connectTask)
            {
                try { socket.Close(); } 
                catch { }
            }

            await connectTask;

            return;
        }
    }
}
