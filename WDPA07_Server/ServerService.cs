/* 
 * FILE: ServerService.cs
 * AUTHOR: Rodrigo, Brandy, Jules
 * DATE: 2026-02-01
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

        //reference to the server logic class serverMesssage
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

                //create a new thread to run the method Startlistener, mark it as a background thread and start it
                listenerThread = new Thread(messageServer.StartListener);
                listenerThread.IsBackground = true;
                listenerThread.Start();

                Logger.Log("Listener thread started");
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
