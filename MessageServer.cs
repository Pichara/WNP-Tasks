using System.Net.Sockets;
using System.Threading;

var tcp = new TcpClient();
await tcp.ConnectAsync("127.0.0.1", 5000).WaitAsync(cancellationToken);