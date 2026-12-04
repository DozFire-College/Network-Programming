using System;
using System.Net;
using System.Net.Sockets;

namespace WindowsFormsApp1
{
    public class TimeClient
    {
        public string ServerIp { get; private set; }

        public string GetDate(string host, int port)
        {
            return Request(host, port, "DATE");
        }

        public string GetTime(string host, int port)
        {
            return Request(host, port, "TIME");
        }

        string Request(string host, int port, string request)
        {
            Socket soc = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                soc.Connect(host, port);
                soc.ReceiveTimeout = 5000;
                ServerIp = ((IPEndPoint)soc.RemoteEndPoint).Address.ToString();
                Helper.Send(soc, request);
                soc.Shutdown(SocketShutdown.Send);
                return Helper.Receive(soc);
            }
            finally
            {
                soc.Close();
            }
        }
    }
}
