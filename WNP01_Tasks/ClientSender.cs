///File: ClientSender.cs
<<<<<<< HEAD
///Proggrammer: Rodrigo P Gomes
///Date: 2025-11-26
=======
///Programmer: Rodrigo Gomes, Brandy Doan
///Date: 2026-02-01
>>>>>>> e1089a9 (1. fixed ungraceful stop)
///Description: This class handles all client sending of messages to the server.
///Modified: 2026-01-31 - Removed WPF dependency and added ACK handling.

using System;
using System.Net.Sockets;
using System.Text;

namespace WNP01_Tasks
{
    /// <summary>
    /// ClientSender sends protocol messages to the server using TCP/IP.
    /// </summary>
    public class ClientSender
    {
        /// <summary>
        /// Sends one protocol message to the server and waits for server ACK
        /// </summary>
        /// <param name="message">MessageProtocol payload</param>
        /// <returns>true if ACK received, false otherwise</returns>
        public Boolean SendMessageToServer(MessageProtocol message)
        {
            Socket sender = null;
            Boolean success = false;

            try
            {
                sender = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                sender.Connect(message.ServerIp, message.ServerPort);

                String protocolMessage =
                    message.Words + "|" +
                    message.SourceIp + "|" +
                    message.SourcePort + "|" +
                    message.DestIp + "|" +
                    message.DestPort;

                Byte[] msgBytes = Encoding.UTF8.GetBytes(protocolMessage);
                sender.Send(msgBytes);

                Byte[] ackBuffer = new Byte[1024];
                Int32 ackBytes = sender.Receive(ackBuffer);
                String ackText = Encoding.UTF8.GetString(ackBuffer, 0, ackBytes);

                if (ackText == "ACK")
                {
                    success = true;
                }
            }
            catch
            {
                success = false;
            }

            try
            {
                if (sender != null)
                {
                    sender.Close();
                }
            }
            catch
            {
            }

            return success;
        }
    }
}
