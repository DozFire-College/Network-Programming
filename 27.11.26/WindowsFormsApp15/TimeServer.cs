using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace WindowsFormsApp15
{
    public class TimeServer
    {
        Socket listener;
        Thread listen;
        bool work;

        public event Action<string, string, string> Received;

        public void Start(int port)
        {
            listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Any, port));
            listener.Listen(10);
            work = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
        }

        public void Stop()
        {
            work = false;
            if (listener != null)
                listener.Close();
        }

        string GetAnswer(string request)
        {
            if (request == "DATE")
                return DateTime.Now.ToShortDateString();
            if (request == "TIME")
                return DateTime.Now.ToLongTimeString();
            return "Неизвестный запрос";
        }

        void Listener()
        {
            while (work)
            {
                Socket soc;
                try
                {
                    soc = listener.Accept();
                }
                catch
                {
                    work = false;
                    return;
                }
                try
                {
                    soc.ReceiveTimeout = 5000;
                    string ip = ((IPEndPoint)soc.RemoteEndPoint).Address.ToString();
                    string request = Helper.Receive(soc).Trim().ToUpper();
                    string answer = GetAnswer(request);
                    Helper.Send(soc, answer);
                    soc.Shutdown(SocketShutdown.Both);
                    if (Received != null)
                        Received(ip, request, answer);
                }
                catch (SocketException)
                {
                }
                finally
                {
                    soc.Close();
                }
            }
        }
    }
}
