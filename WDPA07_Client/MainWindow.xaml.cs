/// <file>
/// MainWindow.xaml.cs
/// </file>
/// <project>
/// Windows Desktop Programming Final Assignment
/// </project>
/// <author>
/// Nicholas Reilly
/// </author>
/// <date>
/// November 23 2025
/// </date>
/// <description>
/// The client in the client server architecture. Uses a Receive and Sender thread to send information in a definied struct.
/// </description>
/// <references>
/// Deitel, P., & Deitel, H. (2017). *C# 6 for Programmers Sixth Edition* 
/// (Sixth, Ser. Deitel Development Series). Pearson Education.
/// </references>
/// Version History: 
/// Rodrigo 11/26: Added the clientListener methods to properly stop the listener when closing the window, and modified the constructor to start the listener when the window is loaded.

using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Configuration;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using System.ComponentModel;

namespace WDPA07_Client
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        //Initialize class level variables.
        delegate void MyCallBack(Object obj);
        public Thread receiverThread;
        public Thread senderThread;
        public string ip = ConfigurationManager.AppSettings["ipAddress"];
        public string port = ConfigurationManager.AppSettings["portNumber"];
        public string serverIp = ConfigurationManager.AppSettings["serverIpAddress"];
        public string serverPort = ConfigurationManager.AppSettings["serverPortNumber"];
        public string clientName = ConfigurationManager.AppSettings["clientName"];
        public string sendIP;
        private ClientListener clientListener;
        public string sendPort;

        /// <summary>
        /// Define the MessageProtocol struct to include destination and server information
        /// </summary>
        public struct MessageProtocol
        {
            public string words;
            public string sourceIp;
            public string sourcePort;
            public string destIp;
            public string destPort;
            public string serverIp;
            public string serverPort;

        };
        /// <summary>
        /// MainWindow constructor.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();


            //Place the content on the UI labels so the user knows what their IP and Port is. This is used so someone can send a message to their machine.
            IpLabel.Content = ip;
            PortLabel.Content = port;
            

            //Clear the boxes on launch.
            SendBox.Clear();
            SendIPBox.Clear();
            SendPortBox.Clear();
        }

        /// <summary>
        /// Opens the About Window properly, unable to be resized or closed with window controls.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void AboutMenuButton_Click(object sender, RoutedEventArgs e)
        {
            About aboutWindow = new About();
            aboutWindow.ShowDialog();
        }

        /// <summary>
        /// Method for handling logic when the user presses the Send button.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void SendBtn_Click(object sender, RoutedEventArgs e)
        {
            //Grab the message out of the textbox and apply to a string.
            string content = SendBox.Text;

            sendIP = SendIPBox.Text;
            sendPort = SendPortBox.Text;

            //Check to see if its empty. If so, throw an error.
            if (string.IsNullOrEmpty(content))
            {
                MessageBox.Show("Message string can not be empty. Please enter a message to send.");
                return;
            }

            if (string.IsNullOrEmpty(sendIP))
            {
                MessageBox.Show("The IP Address you are sending to can not be empty. Please enter a valid Ipv4 address.");
                return;
            }
            if (string.IsNullOrEmpty(sendPort))
            {
                MessageBox.Show("The Port you are trying to append to the send Ip address can not be empty. Please enter a valid available port.");
                return;
            }

            string fullMessage = $"[{clientName}@{port}] {content}";


            //Define a new MessageProtocol struct and package the data.
            MessageProtocol message = new MessageProtocol
            {
                words = fullMessage,
                sourceIp = ip,          //This IP from App.config
                sourcePort = port,      //This port from App.config
                destIp = sendIP,        //Ip to send from "Send to IP"
                destPort = sendPort,    //Port to send from "Send to Port"
                serverIp = serverIp,    //Server Port from App.config
                serverPort = serverPort //Server Port from App.config
            };


            //Create a Worker instance.
            ClientSender newSender = new ClientSender();

            //Create the Sender thread.
            ParameterizedThreadStart sendDelegate = new ParameterizedThreadStart(newSender.SendMessage);
            senderThread = new Thread(sendDelegate);
            senderThread.Start(message);

        }


        /// <summary>
        /// Method to append received messages to the TransactionLog Listbox.
        /// </summary>
        /// <param name="msg"></param>
        public void AppendReceivedMessage(string msg) //To Be more used yet with the ACK
        {
            
            SetTextDispatch(msg);
        }

        /// <summary>
        /// Method to handle cross thread dispatching so when a client receives a response, they can display it in the TransactioLog Lisbox.
        /// </summary>
        /// <param name="str"></param>
        private void SetTextDispatch(object str)
        {
            //Create a Dispatcher for the TransactioLog.
            Dispatcher dispatcher = TransactionLog.Dispatcher;

            //If the calling thread is not the one associated with the dispatcher, initiate callback.
            if (!dispatcher.CheckAccess())
            {
                MyCallBack callback = new MyCallBack(SetTextDispatch);
                dispatcher.Invoke(callback, new object[] { str });
            }

            //Success.
            else
            {
                TransactionLog.Items.Add((string)str);
            }
        }

        /// <summary>
        /// Method to handle logic when the user presses the Exit button.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ExitBtn_Click(object sender, RoutedEventArgs e)
        {
            //Join the threads to kill them gracefully.
            if (senderThread != null)
            {
                senderThread.Join();
            }

            if (receiverThread != null)
            {
                receiverThread.Join();
            }

            Application.Current.Shutdown();
        }


        /// <summary>
        /// Method to handle logic when the window is loaded.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            String myIp = ip;
            Int32 myPort = int.Parse(port);

            clientListener = new ClientListener(myIp, myPort, SetTextDispatch);
            clientListener.Start();
        }

        /// <summary>
        /// Method to handle logic when the window is closing.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Closing(object sender, CancelEventArgs e)
        {
         
            //Stoping listener
            if (clientListener != null)
            {
                clientListener.Stop();
            }

            //manually call thread cleanup
            if (senderThread != null)
            {
                senderThread.Join();
            }

            if (receiverThread != null)
            {
                receiverThread.Join();
            }
        }
    }
}
