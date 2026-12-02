using System;
using System.IO;
using System.Net.Sockets;

namespace WindowsFormsApp14
{
    public class ClientInfo
    {
        public string Login;
        public string EndPoint;
        public DateTime ConnectTime;
        public int Requests;
        public TcpClient Tcp;
        public StreamReader Reader;
        public StreamWriter Writer;

        public void Send(string text)
        {
            try
            {
                Writer.WriteLine(text);
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public void Close()
        {
            try
            {
                Tcp.Close();
            }
            catch (Exception)
            {
            }
        }

        public override string ToString()
        {
            string name = Login == null ? "(вход...)" : Login;
            return name + " (" + EndPoint + ") с " + ConnectTime.ToLongTimeString() + ", запросов: " + Requests;
        }
    }
}
