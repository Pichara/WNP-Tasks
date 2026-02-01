///File: MessageProtocol.cs
///Programmer: Rodrigo P Gomes, Brandy Doan, Jules Shala
///Date: 2026-02-01
///Description: Stores the protocol fields used by the console client to send messages to the server.

using System;

namespace WNP01_Tasks
{
    /// <summary>
    /// MessageProtocol holds all fields required to build the client-to-server protocol message.
    /// </summary>
    public struct MessageProtocol
    {
        public String Words;
        public String SourceIp;
        public Int32 SourcePort;
        public String DestIp;
        public Int32 DestPort;
        public String ServerIp;
        public Int32 ServerPort;
    }
}
