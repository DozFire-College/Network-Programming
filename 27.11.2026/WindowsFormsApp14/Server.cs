using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WindowsFormsApp14
{
    public class Server
    {
        TcpListener listener;
        Thread listen;
        bool work;
        List<ClientInfo> clients = new List<ClientInfo>();
        Dictionary<string, string> users = new Dictionary<string, string>();
        Dictionary<string, DateTime> blocked = new Dictionary<string, DateTime>();
        object locker = new object();
        object fileLocker = new object();

        public int Port { get; private set; }
        public int MaxRequests { get; set; }
        public int MaxClients { get; set; }
        public string LogFile { get; set; }
        public string UsersFile { get; set; }

        public bool IsWorking
        {
            get { return work; }
        }

        public event Action<string> Log;
        public event Action ClientsChanged;

        public Server()
        {
            MaxRequests = 5;
            MaxClients = 3;
            LogFile = "log.txt";
            UsersFile = "users.txt";
        }

        public void Start(int port)
        {
            if (work)
                return;
            Port = port;
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            work = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
            OnLog("Сервер запущен, порт " + port);
        }

        public void Stop()
        {
            if (!work)
                return;
            work = false;
            listener.Stop();
            List<ClientInfo> list;
            lock (locker)
                list = clients.ToList();
            foreach (ClientInfo c in list)
                c.Close();
            OnLog("Сервер остановлен");
        }

        void Listener()
        {
            while (work)
            {
                TcpClient tcp;
                try
                {
                    tcp = listener.AcceptTcpClient();
                }
                catch (SocketException)
                {
                    return;
                }
                catch (InvalidOperationException)
                {
                    return;
                }
                Thread t = new Thread(() => Work(tcp));
                t.IsBackground = true;
                t.Start();
            }
        }

        void Work(TcpClient tcp)
        {
            ClientInfo c = new ClientInfo();
            c.Tcp = tcp;
            c.EndPoint = tcp.Client.RemoteEndPoint.ToString();
            c.ConnectTime = DateTime.Now;
            NetworkStream ns = tcp.GetStream();
            c.Reader = new StreamReader(ns, Encoding.UTF8);
            c.Writer = new StreamWriter(ns, new UTF8Encoding(false));
            c.Writer.AutoFlush = true;

            bool full;
            lock (locker)
            {
                full = clients.Count >= MaxClients;
                if (!full)
                    clients.Add(c);
            }
            if (full)
            {
                c.Send("BUSY|Сервер сейчас находится под максимальной нагрузкой. Попробуйте подключиться через некоторое время");
                c.Close();
                OnLog("Отклонено подключение " + c.EndPoint + ": достигнуто максимальное количество клиентов (" + MaxClients + ")");
                return;
            }
            c.Send("READY|");
            OnClientsChanged();

            try
            {
                if (Login(c))
                    Loop(c);
            }
            catch (IOException)
            {
            }
            catch (ObjectDisposedException)
            {
            }

            lock (locker)
                clients.Remove(c);
            c.Close();
            if (c.Login != null)
                OnLog("Отключился " + c.Login + " (" + c.EndPoint + "), время отключения: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + ", запросов: " + c.Requests);
            OnClientsChanged();
        }

        bool Login(ClientInfo c)
        {
            string line = c.Reader.ReadLine();
            if (line == null)
                return false;
            string[] parts = line.Split('|');
            if (parts.Length != 3 || parts[0] != "LOGIN")
            {
                c.Send("ERROR|Неверный запрос");
                return false;
            }
            string login = parts[1];
            string password = parts[2];
            string error = null;
            lock (locker)
            {
                string p;
                if (!users.TryGetValue(login, out p) || p != password)
                    error = "Неверное имя пользователя или пароль";
                else if (clients.Any(x => x.Login == login))
                    error = "Пользователь " + login + " уже подключён";
                else if (blocked.ContainsKey(login) && blocked[login] > DateTime.Now)
                    error = "Лимит запросов исчерпан. Следующая сессия будет доступна через " + (int)Math.Ceiling((blocked[login] - DateTime.Now).TotalSeconds) + " сек.";
                else
                    c.Login = login;
            }
            if (error != null)
            {
                c.Send("ERROR|" + error);
                OnLog("Отказ в подключении " + c.EndPoint + " (" + login + "): " + error);
                return false;
            }
            c.Send("OK|" + MaxRequests);
            OnLog("Подключился " + login + " (" + c.EndPoint + "), время подключения: " + c.ConnectTime.ToString("dd.MM.yyyy HH:mm:ss"));
            OnClientsChanged();
            return true;
        }

        void Loop(ClientInfo c)
        {
            while (work)
            {
                string line = c.Reader.ReadLine();
                if (line == null || line == "EXIT")
                    return;
                string[] parts = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2)
                {
                    c.Send("ERROR|Нужно указать две валюты, например: USD EURO");
                    continue;
                }
                string from = parts[0].ToUpper();
                string to = parts[1].ToUpper();
                double rate;
                if (!Rates.TryGet(from, to, out rate))
                {
                    c.Send("ERROR|Неизвестная валюта: " + line);
                    OnLog(c.Login + " запросил " + from + " " + to + " - неизвестная валюта");
                    continue;
                }
                c.Requests++;
                string answer = "1 " + from + " = " + rate.ToString("0.####") + " " + to;
                c.Send("RATE|" + answer);
                OnLog(c.Login + " запросил курс " + from + " " + to + ": " + answer);
                OnClientsChanged();
                if (c.Requests >= MaxRequests)
                {
                    lock (locker)
                        blocked[c.Login] = DateTime.Now.AddMinutes(1);
                    c.Send("LIMIT|Достигнуто максимальное количество запросов (" + MaxRequests + "). Следующая сессия будет возможна через минуту");
                    OnLog(c.Login + " исчерпал лимит запросов (" + MaxRequests + "), соединение разорвано");
                    return;
                }
            }
        }

        public List<ClientInfo> GetClients()
        {
            lock (locker)
                return clients.ToList();
        }

        public List<string> GetUsers()
        {
            lock (locker)
                return users.Keys.OrderBy(x => x).ToList();
        }

        public bool AddUser(string login, string password)
        {
            lock (locker)
            {
                if (users.ContainsKey(login))
                    return false;
                users.Add(login, password);
            }
            SaveUsers();
            OnLog("Добавлен пользователь " + login);
            return true;
        }

        public void RemoveUser(string login)
        {
            ClientInfo c;
            lock (locker)
            {
                if (!users.Remove(login))
                    return;
                c = clients.FirstOrDefault(x => x.Login == login);
            }
            SaveUsers();
            OnLog("Удалён пользователь " + login);
            if (c != null)
            {
                c.Send("LIMIT|Ваша учётная запись удалена с сервера");
                c.Close();
            }
        }

        public void LoadUsers()
        {
            if (!File.Exists(UsersFile))
                return;
            lock (locker)
            {
                users.Clear();
                foreach (string line in File.ReadAllLines(UsersFile, Encoding.UTF8))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length == 2 && parts[0] != "" && !users.ContainsKey(parts[0]))
                        users.Add(parts[0], parts[1]);
                }
            }
        }

        void SaveUsers()
        {
            List<string> lines;
            lock (locker)
                lines = users.Select(x => x.Key + "|" + x.Value).ToList();
            lock (fileLocker)
            {
                try
                {
                    File.WriteAllLines(UsersFile, lines, Encoding.UTF8);
                }
                catch (IOException)
                {
                }
            }
        }

        void OnLog(string text)
        {
            string line = "[" + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss") + "] " + text;
            lock (fileLocker)
            {
                try
                {
                    File.AppendAllText(LogFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch (IOException)
                {
                }
            }
            if (Log != null)
                Log(line);
        }

        void OnClientsChanged()
        {
            if (ClientsChanged != null)
                ClientsChanged();
        }
    }
}
