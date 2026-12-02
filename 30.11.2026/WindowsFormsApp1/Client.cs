using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WindowsFormsApp1
{
    public class Client
    {
        UdpClient udp;
        Thread listen;
        Thread ping;
        Thread wait;
        IPEndPoint server;
        bool work;
        int session;
        bool lost;
        DateTime lastAnswer;

        public string Name { get; private set; }
        public bool IsLogged { get; private set; }

        public event Action<string> LoggedIn;
        public event Action<string> Error;
        public event Action<string> Kicked;
        public event Action<bool> StatusChanged;
        public event Action<string, string> MessageReceived;
        public event Action<string, string, string> PrivateReceived;
        public event Action<string, string, string> RoomMessageReceived;
        public event Action<string, string> RoomSystemReceived;
        public event Action<string> SystemReceived;
        public event Action<string> InfoReceived;
        public event Action<List<string>> UsersChanged;
        public event Action<List<RoomInfo>> RoomsChanged;
        public event Action<string> Joined;
        public event Action<string> Left;

        public void Login(string host, int port, string name, string pass)
        {
            Start(host, port, name);
            SendText("LOGIN|" + Name + "|" + pass);
        }

        public void Register(string host, int port, string name, string pass)
        {
            Start(host, port, name);
            SendText("REG|" + Name + "|" + pass);
        }

        public void Logout()
        {
            if (!work)
                return;
            work = false;
            if (IsLogged)
                SendText("LOGOUT|");
            IsLogged = false;
            udp.Close();
        }

        public void SendMessage(string text)
        {
            if (IsLogged)
                SendText("MSG|" + text);
        }

        public void SendPrivate(string to, string text)
        {
            if (IsLogged)
                SendText("PRIV|" + to + "|" + text);
        }

        public void CreateRoom(string name, int max)
        {
            if (IsLogged)
                SendText("CREATE|" + name + "|" + max);
        }

        public void JoinRoom(string name)
        {
            if (IsLogged)
                SendText("JOIN|" + name);
        }

        public void LeaveRoom(string name)
        {
            if (IsLogged)
                SendText("LEAVE|" + name);
        }

        public void SendRoom(string name, string text)
        {
            if (IsLogged)
                SendText("RMSG|" + name + "|" + text);
        }

        public static string Clean(string text)
        {
            return text.Replace("|", "").Replace(",", "").Replace(":", "").Trim();
        }

        void Start(string host, int port, string name)
        {
            Logout();
            server = new IPEndPoint(GetAddress(host), port);
            Name = Clean(name);
            udp = new UdpClient(0);
            UdpClient u = udp;
            int id = ++session;
            work = true;
            IsLogged = false;
            lost = false;
            lastAnswer = DateTime.Now;
            listen = new Thread(() => Listener(u));
            listen.IsBackground = true;
            listen.Start();
            wait = new Thread(() => Waiter(id));
            wait.IsBackground = true;
            wait.Start();
        }

        void Waiter(int id)
        {
            Thread.Sleep(5000);
            if (work && id == session && !IsLogged)
            {
                Logout();
                if (Error != null)
                    Error("Сервер не отвечает");
            }
        }

        void Pinger(int id)
        {
            while (work && id == session)
            {
                SendText("PING|");
                Thread.Sleep(3000);
                if (work && id == session && !lost && (DateTime.Now - lastAnswer).TotalSeconds > 10)
                {
                    lost = true;
                    SetStatus(false);
                }
            }
        }

        void Listener(UdpClient u)
        {
            while (true)
            {
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] buff;
                try
                {
                    buff = u.Receive(ref ep);
                }
                catch (SocketException)
                {
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                if (u != udp || !work)
                    return;
                string text = Encoding.UTF8.GetString(buff);
                int i = text.IndexOf('|');
                if (i < 0)
                    continue;
                string cmd = text.Substring(0, i);
                string data = text.Substring(i + 1);
                lastAnswer = DateTime.Now;
                if (lost)
                {
                    lost = false;
                    SetStatus(true);
                }
                if (cmd == "ERR" || cmd == "KICK")
                {
                    work = false;
                    IsLogged = false;
                    u.Close();
                    if (cmd == "ERR" && Error != null)
                        Error(data);
                    if (cmd == "KICK" && Kicked != null)
                        Kicked(data);
                    return;
                }
                Process(cmd, data);
            }
        }

        void Process(string cmd, string data)
        {
            string[] parts;
            if (cmd == "OK")
            {
                if (IsLogged)
                    return;
                Name = data;
                IsLogged = true;
                int id = session;
                ping = new Thread(() => Pinger(id));
                ping.IsBackground = true;
                ping.Start();
                if (LoggedIn != null)
                    LoggedIn(data);
            }
            else if (cmd == "MSG")
            {
                parts = data.Split(new char[] { '|' }, 2);
                if (parts.Length == 2 && MessageReceived != null)
                    MessageReceived(parts[0], parts[1]);
            }
            else if (cmd == "PRIV")
            {
                parts = data.Split(new char[] { '|' }, 3);
                if (parts.Length == 3 && PrivateReceived != null)
                    PrivateReceived(parts[0], parts[1], parts[2]);
            }
            else if (cmd == "RMSG")
            {
                parts = data.Split(new char[] { '|' }, 3);
                if (parts.Length == 3 && RoomMessageReceived != null)
                    RoomMessageReceived(parts[0], parts[1], parts[2]);
            }
            else if (cmd == "RSYS")
            {
                parts = data.Split(new char[] { '|' }, 2);
                if (parts.Length == 2 && RoomSystemReceived != null)
                    RoomSystemReceived(parts[0], parts[1]);
            }
            else if (cmd == "SYS")
            {
                if (SystemReceived != null)
                    SystemReceived(data);
            }
            else if (cmd == "INFO")
            {
                if (InfoReceived != null)
                    InfoReceived(data);
            }
            else if (cmd == "USERS")
            {
                List<string> list = data.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                if (UsersChanged != null)
                    UsersChanged(list);
            }
            else if (cmd == "ROOMS")
            {
                List<RoomInfo> list = new List<RoomInfo>();
                foreach (string s in data.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    parts = s.Split(':');
                    if (parts.Length != 3)
                        continue;
                    RoomInfo r = new RoomInfo();
                    r.Name = parts[0];
                    int.TryParse(parts[1], out r.Count);
                    int.TryParse(parts[2], out r.Max);
                    list.Add(r);
                }
                if (RoomsChanged != null)
                    RoomsChanged(list);
            }
            else if (cmd == "JOINED")
            {
                if (Joined != null)
                    Joined(data);
            }
            else if (cmd == "LEFT")
            {
                if (Left != null)
                    Left(data);
            }
        }

        void SendText(string text)
        {
            byte[] buff = Encoding.UTF8.GetBytes(text);
            try
            {
                udp.Send(buff, buff.Length, server);
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        void SetStatus(bool value)
        {
            if (StatusChanged != null)
                StatusChanged(value);
        }

        IPAddress GetAddress(string host)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip))
                return ip;
            return Dns.GetHostAddresses(host).First(x => x.AddressFamily == AddressFamily.InterNetwork);
        }
    }
}
