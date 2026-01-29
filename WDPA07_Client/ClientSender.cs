///File:
///Proggrammer: Rodrigo P Gomes
///Date: 2025-11-26
///Description: This class handles all client sending of messages to the server

using System;
using System.Net.Sockets;
using System.Text;
//using WDPA07_Server;


namespace WDPA07_Client
{
    /// <summary>
    /// ClientSender class. Again, holds the client code for Receiving and Sending messages.
    /// </summary>
    public class ClientSender
    {
        /// <summary>
        /// Method that handles SendingMessages to a client.
        /// </summary>
        /// <param name="obj"></param>
        public void SendMessage(object obj)
        {
            Socket sender = null;

            try
            {
                //Explicit convert the object we imported into the MessageProtocol struct.
                MainWindow.MessageProtocol message = (MainWindow.MessageProtocol)obj;

                //Assign the struct members data to the variables we will use.
                string contents = message.words;
                string destinationIP = message.serverIp;
                string destinationPort = message.serverPort;

                //Parse the int from the port string
                int realPort;
                if (!int.TryParse(destinationPort, out realPort))
                {
                    //Logger.Log("Invalid server port: " + destinationPort); ///The other logger
                    
                }
                else
                {
                    //Build a socket.
                    sender = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    sender.Connect(destinationIP, realPort);

                    //Build protocol message
                    string protocolMessage =
                        message.words + "|" +
                        message.sourceIp + "|" +
                        message.sourcePort + "|" +
                        message.destIp + "|" +
                        message.destPort;

                    byte[] msg = Encoding.UTF8.GetBytes(protocolMessage);

                    //Send the message to the server
                    sender.Send(msg);
                    sender.Close();
                }
            }
                    
            //Log exception should one occur.
            catch (Exception ex) 
            {
                //Logger.Log($"SendMessage thread error: {ex.ToString()}"); 
            }
        }
    }
}