using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WindowsFormsApp1
{
    public class Client
    {
        TcpClient tcp;
        StreamReader reader;
        StreamWriter writer;
        Thread listen;
        bool work;

        public string Login { get; private set; }
        public int MaxRequests { get; private set; }

        public bool IsConnected
        {
            get { return work; }
        }

        public event Action<string> Answer;
        public event Action<string> Error;
        public event Action<string> Closed;

        public string Connect(string host, int port, string login, string password)
        {
            Disconnect();
            TcpClient t = new TcpClient();
            t.Connect(host, port);
            t.ReceiveTimeout = 5000;
            NetworkStream ns = t.GetStream();
            StreamReader r = new StreamReader(ns, Encoding.UTF8);
            StreamWriter w = new StreamWriter(ns, new UTF8Encoding(false));
            w.AutoFlush = true;

            string line = r.ReadLine();
            if (line == null)
            {
                t.Close();
                return "Сервер разорвал соединение";
            }
            if (line.StartsWith("BUSY|"))
            {
                t.Close();
                return line.Substring(5);
            }

            w.WriteLine("LOGIN|" + login + "|" + password);
            line = r.ReadLine();
            if (line == null)
            {
                t.Close();
                return "Сервер разорвал соединение";
            }
            if (!line.StartsWith("OK|"))
            {
                t.Close();
                int i = line.IndexOf('|');
                return i < 0 ? line : line.Substring(i + 1);
            }

            int max;
            int.TryParse(line.Substring(3), out max);
            MaxRequests = max;
            Login = login;
            t.ReceiveTimeout = 0;
            tcp = t;
            reader = r;
            writer = w;
            work = true;
            listen = new Thread(() => Listener(r));
            listen.IsBackground = true;
            listen.Start();
            return null;
        }

        public void Request(string from, string to)
        {
            if (!work)
                return;
            try
            {
                writer.WriteLine(from + " " + to);
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public void Disconnect()
        {
            if (!work)
                return;
            work = false;
            try
            {
                writer.WriteLine("EXIT");
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            Close();
        }

        void Listener(StreamReader r)
        {
            string reason = "Соединение с сервером разорвано";
            try
            {
                while (true)
                {
                    string line = r.ReadLine();
                    if (line == null)
                        break;
                    int i = line.IndexOf('|');
                    string cmd = i < 0 ? line : line.Substring(0, i);
                    string data = i < 0 ? "" : line.Substring(i + 1);
                    if (cmd == "RATE")
                    {
                        if (Answer != null)
                            Answer(data);
                    }
                    else if (cmd == "ERROR")
                    {
                        if (Error != null)
                            Error(data);
                    }
                    else if (cmd == "LIMIT")
                    {
                        reason = data;
                        break;
                    }
                }
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            if (r != reader || !work)
                return;
            work = false;
            Close();
            if (Closed != null)
                Closed(reason);
        }

        void Close()
        {
            try
            {
                if (tcp != null)
                    tcp.Close();
            }
            catch (Exception)
            {
            }
        }
    }
}
