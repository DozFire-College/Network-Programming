using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace WindowsFormsApp14
{
    public class Server
    {
        UdpClient udp;
        Thread listen;
        Thread check;
        bool work;
        List<ClientInfo> clients = new List<ClientInfo>();
        List<Room> rooms = new List<Room>();
        Dictionary<string, string> users = new Dictionary<string, string>();
        Dictionary<string, DateTime> bans = new Dictionary<string, DateTime>();
        List<string> deleted = new List<string>();
        List<string> words = new List<string>();
        object locker = new object();
        string folder = AppDomain.CurrentDomain.BaseDirectory;

        public int Port { get; private set; }

        public event Action<string> Log;
        public event Action ClientsChanged;
        public event Action<ViolationInfo> Violation;

        public Server(int port)
        {
            Port = port;
            Load();
        }

        public void Start()
        {
            udp = new UdpClient(Port);
            work = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
            check = new Thread(new ThreadStart(Checker));
            check.IsBackground = true;
            check.Start();
            OnLog("Сервер запущен, порт " + Port);
        }

        public void Stop()
        {
            if (!work)
                return;
            work = false;
            SendAll("KICK|Сервер остановлен");
            udp.Close();
        }

        void Listener()
        {
            while (work)
            {
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
                byte[] buff;
                try
                {
                    buff = udp.Receive(ref ep);
                }
                catch (SocketException)
                {
                    continue;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                string text = Encoding.UTF8.GetString(buff);
                int i = text.IndexOf('|');
                if (i < 0)
                    continue;
                try
                {
                    Process(text.Substring(0, i), text.Substring(i + 1), ep);
                }
                catch (Exception ex)
                {
                    OnLog("Ошибка: " + ex.Message);
                }
            }
        }

        void Checker()
        {
            while (work)
            {
                Thread.Sleep(1000);
                List<ClientInfo> old;
                List<string> ended;
                lock (locker)
                {
                    old = clients.Where(x => (DateTime.Now - x.LastTime).TotalSeconds > 10).ToList();
                    ended = bans.Where(x => x.Value <= DateTime.Now).Select(x => x.Key).ToList();
                    foreach (string name in ended)
                        bans.Remove(name);
                    if (ended.Count > 0)
                        SaveBans();
                }
                foreach (ClientInfo c in old)
                    Logout(c, "отключился (нет ответа)");
                foreach (string name in ended)
                    OnLog("Бан пользователя " + name + " закончился");
                if (ended.Count > 0)
                    OnClientsChanged();
            }
        }

        void Process(string cmd, string data, IPEndPoint ep)
        {
            string[] parts = data.Split(new char[] { '|' }, 2);
            if (cmd == "REG" || cmd == "LOGIN")
            {
                if (parts.Length < 2)
                    return;
                if (cmd == "REG")
                    Register(parts[0].Trim(), parts[1], ep);
                else
                    Login(parts[0].Trim(), parts[1], ep);
                return;
            }
            ClientInfo c = Find(ep);
            if (c == null)
            {
                if (cmd == "PING")
                    SendTo(ep, "KICK|Соединение с сервером потеряно");
                return;
            }
            c.LastTime = DateTime.Now;
            if (cmd == "PING")
                SendTo(ep, "PONG|");
            else if (cmd == "LOGOUT")
                Logout(c, "вышел из чата");
            else if (cmd == "MSG")
                SendMessage(c, data);
            else if (cmd == "PRIV" && parts.Length == 2)
                SendPrivate(c, parts[0], parts[1]);
            else if (cmd == "CREATE" && parts.Length == 2)
            {
                int max;
                if (!int.TryParse(parts[1], out max))
                    max = 10;
                CreateRoom(c, parts[0].Trim(), max);
            }
            else if (cmd == "JOIN")
                JoinRoom(c, data);
            else if (cmd == "LEAVE")
                LeaveRoom(c, data);
            else if (cmd == "RMSG" && parts.Length == 2)
                SendRoom(c, parts[0], parts[1]);
        }

        void Register(string name, string pass, IPEndPoint ep)
        {
            if (!CheckName(name))
            {
                SendTo(ep, "ERR|Логин не должен быть пустым, длиннее 20 символов и содержать символы | , :");
                return;
            }
            if (pass.Length < 3)
            {
                SendTo(ep, "ERR|Пароль должен быть не короче 3 символов");
                return;
            }
            string error = null;
            lock (locker)
            {
                if (deleted.Contains(name))
                    error = "Этот логин удалён администратором";
                else if (users.ContainsKey(name))
                    error = "Такой логин уже зарегистрирован";
                else
                {
                    users.Add(name, Hash(pass));
                    SaveUsers();
                }
            }
            if (error != null)
            {
                SendTo(ep, "ERR|" + error);
                return;
            }
            OnLog("Зарегистрирован пользователь " + name);
            Login(name, pass, ep);
        }

        void Login(string name, string pass, IPEndPoint ep)
        {
            string error = null;
            lock (locker)
            {
                DateTime time;
                if (deleted.Contains(name))
                    error = "Ваш аккаунт удалён администратором";
                else if (!users.ContainsKey(name) || users[name] != Hash(pass))
                    error = "Неверный логин или пароль";
                else if (bans.TryGetValue(name, out time) && time > DateTime.Now)
                    error = "Вы заблокированы до " + time.ToString("dd.MM.yyyy HH:mm:ss");
                else
                {
                    ClientInfo c = clients.FirstOrDefault(x => x.Name == name);
                    if (c != null && !c.EndPoint.Equals(ep))
                        error = "Пользователь " + name + " уже в сети";
                    else if (c == null)
                    {
                        c = new ClientInfo();
                        c.Name = name;
                        c.EndPoint = ep;
                        clients.Add(c);
                    }
                    if (c != null)
                        c.LastTime = DateTime.Now;
                }
            }
            if (error != null)
            {
                SendTo(ep, "ERR|" + error);
                OnLog("Отказ во входе для " + name + ": " + error);
                return;
            }
            SendTo(ep, "OK|" + name);
            OnLog("Пользователь " + name + " вошёл в чат (" + ep + ")");
            SendAll("SYS|" + name + " вошёл в чат");
            SendUsers();
            SendRooms();
            OnClientsChanged();
        }

        void Logout(ClientInfo c, string text)
        {
            List<string> left;
            lock (locker)
            {
                if (!clients.Remove(c))
                    return;
                left = RemoveFromRooms(c.Name);
            }
            foreach (string room in left)
                SendRoomText(room, "RSYS|" + room + "|" + c.Name + " покинул комнату");
            OnLog("Пользователь " + c.Name + " " + text);
            SendAll("SYS|" + c.Name + " " + text);
            SendUsers();
            SendRooms();
            OnClientsChanged();
        }

        void SendMessage(ClientInfo c, string text)
        {
            if (text.Trim() == "")
                return;
            text = Censor(c.Name, text, "Общий чат");
            SendAll("MSG|" + c.Name + "|" + text);
            OnLog("[Общий чат] " + c.Name + ": " + text);
        }

        void SendPrivate(ClientInfo c, string to, string text)
        {
            if (text.Trim() == "")
                return;
            ClientInfo t;
            lock (locker)
                t = clients.FirstOrDefault(x => x.Name == to);
            if (t == null)
            {
                SendTo(c.EndPoint, "INFO|Пользователь " + to + " не в сети");
                return;
            }
            text = Censor(c.Name, text, "Личное сообщение для " + to);
            string msg = "PRIV|" + c.Name + "|" + to + "|" + text;
            SendTo(t.EndPoint, msg);
            if (t != c)
                SendTo(c.EndPoint, msg);
            OnLog("Личное сообщение: " + c.Name + " -> " + to);
        }

        void CreateRoom(ClientInfo c, string name, int max)
        {
            if (!CheckName(name))
            {
                SendTo(c.EndPoint, "INFO|Название комнаты не должно быть пустым, длиннее 20 символов и содержать символы | , :");
                return;
            }
            if (max < 1)
                max = 1;
            if (max > 100)
                max = 100;
            bool exists;
            lock (locker)
            {
                exists = rooms.Any(x => x.Name == name);
                if (!exists)
                {
                    Room r = new Room();
                    r.Name = name;
                    r.Max = max;
                    r.Users.Add(c.Name);
                    rooms.Add(r);
                }
            }
            if (exists)
            {
                SendTo(c.EndPoint, "INFO|Комната " + name + " уже существует");
                return;
            }
            SendTo(c.EndPoint, "JOINED|" + name);
            OnLog("Пользователь " + c.Name + " создал комнату " + name + " (мест: " + max + ")");
            SendRooms();
        }

        void JoinRoom(ClientInfo c, string name)
        {
            string error = null;
            lock (locker)
            {
                Room r = rooms.FirstOrDefault(x => x.Name == name);
                if (r == null)
                    error = "Комната " + name + " не найдена";
                else if (r.Users.Contains(c.Name))
                    error = "Вы уже находитесь в комнате " + name;
                else if (r.Users.Count >= r.Max)
                    error = "Комната " + name + " заполнена";
                else
                    r.Users.Add(c.Name);
            }
            if (error != null)
            {
                SendTo(c.EndPoint, "INFO|" + error);
                return;
            }
            SendTo(c.EndPoint, "JOINED|" + name);
            SendRoomText(name, "RSYS|" + name + "|" + c.Name + " вошёл в комнату");
            OnLog("Пользователь " + c.Name + " вошёл в комнату " + name);
            SendRooms();
        }

        void LeaveRoom(ClientInfo c, string name)
        {
            bool ok;
            bool empty = false;
            lock (locker)
            {
                Room r = rooms.FirstOrDefault(x => x.Name == name);
                ok = r != null && r.Users.Remove(c.Name);
                if (ok && r.Users.Count == 0)
                {
                    rooms.Remove(r);
                    empty = true;
                }
            }
            if (!ok)
                return;
            SendTo(c.EndPoint, "LEFT|" + name);
            OnLog("Пользователь " + c.Name + " покинул комнату " + name);
            if (empty)
                OnLog("Комната " + name + " удалена");
            else
                SendRoomText(name, "RSYS|" + name + "|" + c.Name + " покинул комнату");
            SendRooms();
        }

        void SendRoom(ClientInfo c, string name, string text)
        {
            if (text.Trim() == "")
                return;
            bool ok;
            lock (locker)
            {
                Room r = rooms.FirstOrDefault(x => x.Name == name);
                ok = r != null && r.Users.Contains(c.Name);
            }
            if (!ok)
            {
                SendTo(c.EndPoint, "INFO|Вы не находитесь в комнате " + name);
                return;
            }
            text = Censor(c.Name, text, "Комната " + name);
            SendRoomText(name, "RMSG|" + name + "|" + c.Name + "|" + text);
            OnLog("[" + name + "] " + c.Name + ": " + text);
        }

        string Censor(string name, string text, string place)
        {
            List<string> list;
            lock (locker)
                list = words.ToList();
            string result = text;
            foreach (string w in list)
                result = Regex.Replace(result, @"(?<!\w)" + Regex.Escape(w) + @"(?!\w)", "###", RegexOptions.IgnoreCase);
            if (result != text)
            {
                ViolationInfo v = new ViolationInfo();
                v.Name = name;
                v.Place = place;
                v.Text = text;
                v.Time = DateTime.Now;
                OnLog("Пользователь " + name + " отправил запрещённое слово");
                OnViolation(v);
            }
            return result;
        }

        public void Delete(string name)
        {
            lock (locker)
            {
                users.Remove(name);
                bans.Remove(name);
                if (!deleted.Contains(name))
                    deleted.Add(name);
                SaveUsers();
                SaveBans();
                SaveDeleted();
            }
            Disconnect(name, "Ваш аккаунт удалён администратором", name + " удалён из чата администратором");
            OnLog("Пользователь " + name + " удалён навсегда");
            OnClientsChanged();
        }

        public void Ban(string name, int minutes)
        {
            DateTime time = DateTime.Now.AddMinutes(minutes);
            lock (locker)
            {
                if (!users.ContainsKey(name))
                    return;
                bans[name] = time;
                SaveBans();
            }
            Disconnect(name, "Вы заблокированы администратором до " + time.ToString("dd.MM.yyyy HH:mm:ss"), name + " заблокирован на " + minutes + " мин.");
            OnLog("Пользователь " + name + " заблокирован до " + time.ToString("dd.MM.yyyy HH:mm:ss"));
            OnClientsChanged();
        }

        public void Unban(string name)
        {
            bool ok;
            lock (locker)
            {
                ok = bans.Remove(name);
                if (ok)
                    SaveBans();
            }
            if (ok)
            {
                OnLog("С пользователя " + name + " снят бан");
                OnClientsChanged();
            }
        }

        void Disconnect(string name, string text1, string text2)
        {
            ClientInfo c;
            List<string> left;
            lock (locker)
            {
                c = clients.FirstOrDefault(x => x.Name == name);
                if (c != null)
                    clients.Remove(c);
                left = RemoveFromRooms(name);
            }
            if (c != null)
                SendTo(c.EndPoint, "KICK|" + text1);
            foreach (string room in left)
                SendRoomText(room, "RSYS|" + room + "|" + name + " покинул комнату");
            if (c != null)
                SendAll("SYS|" + text2);
            SendUsers();
            SendRooms();
        }

        public bool AddWord(string word)
        {
            word = word.Trim().ToLower();
            if (word == "")
                return false;
            lock (locker)
            {
                if (words.Contains(word))
                    return false;
                words.Add(word);
                SaveWords();
            }
            OnLog("Добавлено запрещённое слово: " + word);
            return true;
        }

        public void RemoveWord(string word)
        {
            bool ok;
            lock (locker)
            {
                ok = words.Remove(word);
                if (ok)
                    SaveWords();
            }
            if (ok)
                OnLog("Удалено запрещённое слово: " + word);
        }

        public List<ClientInfo> GetClients()
        {
            lock (locker)
                return clients.ToList();
        }

        public List<UserInfo> GetUsers()
        {
            List<UserInfo> list = new List<UserInfo>();
            lock (locker)
            {
                foreach (string name in users.Keys.OrderBy(x => x))
                {
                    UserInfo u = new UserInfo();
                    u.Name = name;
                    u.Online = clients.Any(x => x.Name == name);
                    DateTime time;
                    if (bans.TryGetValue(name, out time))
                        u.BanTime = time;
                    list.Add(u);
                }
            }
            return list;
        }

        public List<string> GetWords()
        {
            lock (locker)
                return words.ToList();
        }

        ClientInfo Find(IPEndPoint ep)
        {
            lock (locker)
                return clients.FirstOrDefault(x => x.EndPoint.Equals(ep));
        }

        List<string> RemoveFromRooms(string name)
        {
            List<string> list = new List<string>();
            foreach (Room r in rooms.ToList())
            {
                if (!r.Users.Remove(name))
                    continue;
                if (r.Users.Count == 0)
                    rooms.Remove(r);
                else
                    list.Add(r.Name);
            }
            return list;
        }

        void SendUsers()
        {
            List<string> list;
            lock (locker)
                list = clients.Select(x => x.Name).OrderBy(x => x).ToList();
            SendAll("USERS|" + string.Join(",", list));
        }

        void SendRooms()
        {
            List<string> list;
            lock (locker)
                list = rooms.Select(x => x.Name + ":" + x.Users.Count + ":" + x.Max).ToList();
            SendAll("ROOMS|" + string.Join(",", list));
        }

        void SendAll(string text)
        {
            List<IPEndPoint> list;
            lock (locker)
                list = clients.Select(x => x.EndPoint).ToList();
            foreach (IPEndPoint ep in list)
                SendTo(ep, text);
        }

        void SendRoomText(string name, string text)
        {
            List<IPEndPoint> list;
            lock (locker)
            {
                Room r = rooms.FirstOrDefault(x => x.Name == name);
                if (r == null)
                    return;
                list = clients.Where(x => r.Users.Contains(x.Name)).Select(x => x.EndPoint).ToList();
            }
            foreach (IPEndPoint ep in list)
                SendTo(ep, text);
        }

        void SendTo(IPEndPoint ep, string text)
        {
            if (udp == null || ep == null)
                return;
            byte[] buff = Encoding.UTF8.GetBytes(text);
            try
            {
                udp.Send(buff, buff.Length, ep);
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        bool CheckName(string name)
        {
            return name != "" && name.Length <= 20 && name.IndexOfAny(new char[] { '|', ',', ':' }) < 0;
        }

        string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
        }

        void Load()
        {
            foreach (string line in ReadLines("users.txt"))
            {
                string[] p = line.Split('|');
                if (p.Length == 2 && !users.ContainsKey(p[0]))
                    users.Add(p[0], p[1]);
            }
            foreach (string line in ReadLines("bans.txt"))
            {
                string[] p = line.Split('|');
                long ticks;
                if (p.Length == 2 && long.TryParse(p[1], out ticks))
                    bans[p[0]] = new DateTime(ticks);
            }
            deleted = ReadLines("deleted.txt");
            if (File.Exists(Path.Combine(folder, "words.txt")))
                words = ReadLines("words.txt");
            else
            {
                words = new List<string> { "дурак", "идиот", "тупой" };
                SaveWords();
            }
        }

        List<string> ReadLines(string file)
        {
            string path = Path.Combine(folder, file);
            if (!File.Exists(path))
                return new List<string>();
            try
            {
                return File.ReadAllLines(path, Encoding.UTF8).Where(x => x.Trim() != "").ToList();
            }
            catch (Exception)
            {
                return new List<string>();
            }
        }

        void WriteLines(string file, IEnumerable<string> lines)
        {
            try
            {
                File.WriteAllLines(Path.Combine(folder, file), lines, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                OnLog("Не удалось сохранить " + file + ": " + ex.Message);
            }
        }

        void SaveUsers()
        {
            WriteLines("users.txt", users.Select(x => x.Key + "|" + x.Value).ToList());
        }

        void SaveBans()
        {
            WriteLines("bans.txt", bans.Select(x => x.Key + "|" + x.Value.Ticks).ToList());
        }

        void SaveDeleted()
        {
            WriteLines("deleted.txt", deleted.ToList());
        }

        void SaveWords()
        {
            WriteLines("words.txt", words.ToList());
        }

        void OnLog(string text)
        {
            if (Log != null)
                Log(text);
        }

        void OnClientsChanged()
        {
            if (ClientsChanged != null)
                ClientsChanged();
        }

        void OnViolation(ViolationInfo v)
        {
            if (Violation != null)
                Violation(v);
        }
    }
}
