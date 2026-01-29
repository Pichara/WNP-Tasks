/* 
 * FILE: ServerService.cs
 * AUTHOR:
 * DATE: 2025-11-27
 * DESCRIPTION:Windows Service entry point for the messaging server.
 * It loads the server IP and port from the config file and
 * starts the listener thread for the MessageServer.
 */
using System;
using System.Configuration;
using System.ServiceProcess;
using System.Threading;

namespace WDPA07_Server
{
    public partial class ServerService : ServiceBase
    {
        //thread that waits for client connection
        private Thread listenerThread;

        //refrence to the server logic class serverMesssage
        private MessageServer messageServer;

        public ServerService()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Called when the service is started.
        /// </summary>
        /// <param name="args"></param>
        protected override void OnStart(string[] args)
        {
            Logger.Log("SERVICE STARTING");

            try
            {
                //reads the server ip and port from app.config
                string ip = ConfigurationManager.AppSettings["serverIpAddress"];
                int port = int.Parse(ConfigurationManager.AppSettings["serverPortNumber"]);

                messageServer = new MessageServer(ip, port);

                //creat new thread to run the method Startlistener, mark it as a bckground thread ans start it
                listenerThread = new Thread(messageServer.StartListener);
                listenerThread.IsBackground = true;
                listenerThread.Start();

                Logger.Log("Listener thread startted");
            }
            catch (Exception ex)
            {
                Logger.Log("OnStart ERROR: " + ex.Message);
            }
        }

        /// <summary>
        /// Called when the service is stopped.
        /// </summary>
        protected override void OnStop()
        {
            Logger.Log("SERVICE STOPPING");
            Thread.Sleep(500);
        }
    }
}
