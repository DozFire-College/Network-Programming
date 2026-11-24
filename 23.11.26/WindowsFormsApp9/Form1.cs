using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp9
{
    public partial class Form1 : Form
    {
        List<string[]> recipes = new List<string[]>()
        {
            new string[] { "Омлет", "яйца, молоко, соль", "Взбить яйца с молоком и солью, вылить на разогретую сковороду и жарить под крышкой 5-7 минут." },
            new string[] { "Блины", "яйца, молоко, мука, сахар, соль, масло", "Смешать яйца, молоко, сахар и соль, постепенно добавить муку и масло. Жарить тонкие блины с двух сторон." },
            new string[] { "Сырники", "творог, яйца, мука, сахар", "Смешать творог с яйцом и сахаром, добавить муку, сформировать сырники и обжарить с двух сторон." },
            new string[] { "Оливье", "картофель, морковь, яйца, колбаса, огурцы, горошек, майонез", "Отварить картофель, морковь и яйца. Нарезать кубиками вместе с колбасой и огурцами, добавить горошек и майонез." },
            new string[] { "Картофельное пюре", "картофель, молоко, масло, соль", "Отварить картофель в подсоленной воде, слить воду, добавить горячее молоко и масло, размять." },
            new string[] { "Гречка с грибами", "гречка, грибы, лук, масло, соль", "Обжарить лук с грибами на масле, добавить промытую гречку, залить водой, посолить и варить 20 минут." },
            new string[] { "Макароны по-флотски", "макароны, фарш, лук, соль", "Отварить макароны. Обжарить фарш с луком, посолить и перемешать с макаронами." },
            new string[] { "Овощной салат", "помидоры, огурцы, лук, масло, соль", "Нарезать помидоры, огурцы и лук, посолить и заправить маслом." },
            new string[] { "Шарлотка", "яблоки, яйца, мука, сахар", "Взбить яйца с сахаром, добавить муку. Нарезать яблоки, залить тестом и выпекать 40 минут при 180 градусах." },
            new string[] { "Борщ", "свекла, капуста, картофель, морковь, лук, мясо, соль", "Сварить бульон из мяса, добавить картофель и капусту, затем обжаренные свеклу, морковь и лук. Варить до готовности." },
            new string[] { "Драники", "картофель, яйца, мука, лук, соль", "Натереть картофель и лук, отжать, добавить яйцо, муку и соль. Жарить на сковороде с двух сторон." },
            new string[] { "Плов", "рис, мясо, морковь, лук, масло, соль", "Обжарить мясо с луком и морковью на масле, добавить рис, залить водой, посолить и тушить 30-40 минут." },
            new string[] { "Гренки", "хлеб, яйца, молоко, соль", "Взбить яйца с молоком и солью, обмакнуть ломтики хлеба и обжарить с двух сторон." },
            new string[] { "Рисовая каша", "рис, молоко, сахар, масло", "Отварить рис в воде до полуготовности, влить молоко, добавить сахар и варить до готовности. Подавать с маслом." }
        };
        int maxRequests = 10;
        TimeSpan period = TimeSpan.FromMinutes(60);
        Dictionary<string, List<DateTime>> history = new Dictionary<string, List<DateTime>>();
        object locker = new object();
        Socket serv;

        public Form1()
        {
            InitializeComponent();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!int.TryParse(textBox1.Text, out port))
            {
                MessageBox.Show("Порт должен быть числом");
                return;
            }
            maxRequests = (int)numericUpDown1.Value;
            period = TimeSpan.FromMinutes((double)numericUpDown2.Value);
            try
            {
                serv = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                serv.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                serv.Bind(new IPEndPoint(IPAddress.Any, port));
                serv.Listen(1000);
            }
            catch (SocketException ex)
            {
                serv.Close();
                serv = null;
                MessageBox.Show(ex.SocketErrorCode + ": " + ex.Message);
                return;
            }
            button1.Enabled = false;
            textBox1.Enabled = false;
            numericUpDown1.Enabled = false;
            numericUpDown2.Enabled = false;
            WriteLog("Сервер запущен. Порт: " + port + ". Лимит: " + maxRequests + " запросов за " + period.TotalMinutes + " мин.");
            while (true)
            {
                Socket client;
                try
                {
                    client = await serv.AcceptAsync();
                }
                catch (Exception)
                {
                    break;
                }
                _ = Task.Run(() => HandleClient(client));
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (serv != null)
            {
                serv.Close();
                serv = null;
            }
        }

        string FindRecipes(string request)
        {
            string[] list = request.ToLower().Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
            if (list.Length == 0)
                return "Не указаны продукты";
            var builder = new StringBuilder();
            int count = 0;
            foreach (string[] recipe in recipes)
            {
                string[] products = recipe[1].Split(',').Select(x => x.Trim()).ToArray();
                if (list.All(x => products.Any(p => p.Contains(x))))
                {
                    count++;
                    builder.AppendLine(count + ". " + recipe[0]);
                    builder.AppendLine("Продукты: " + recipe[1]);
                    builder.AppendLine("Приготовление: " + recipe[2]);
                    builder.AppendLine();
                }
            }
            if (count == 0)
                return "Рецептов с такими продуктами не найдено";
            return "Найдено рецептов: " + count + Environment.NewLine + builder.ToString().TrimEnd();
        }

        bool CheckLimit(string ip, out TimeSpan wait)
        {
            lock (locker)
            {
                if (!history.ContainsKey(ip))
                    history[ip] = new List<DateTime>();
                List<DateTime> times = history[ip];
                DateTime now = DateTime.Now;
                times.RemoveAll(t => now - t >= period);
                if (times.Count >= maxRequests)
                {
                    wait = period - (now - times[0]);
                    return false;
                }
                times.Add(now);
                wait = TimeSpan.Zero;
                return true;
            }
        }

        async Task HandleClient(Socket client)
        {
            string who = client.RemoteEndPoint.ToString();
            string ip = ((IPEndPoint)client.RemoteEndPoint).Address.ToString();
            WriteLog("Подключился: " + who + " (" + DateTime.Now + ")");
            try
            {
                var buffer = new byte[4096];
                var segmentR = new ArraySegment<byte>(buffer, 0, buffer.Length);
                while (true)
                {
                    int recive = await client.ReceiveAsync(segmentR, SocketFlags.None);
                    if (recive == 0)
                        break;
                    string request = Encoding.UTF8.GetString(buffer, 0, recive);
                    if (request == "exit")
                        break;
                    string answer;
                    TimeSpan wait;
                    if (CheckLimit(ip, out wait))
                    {
                        answer = FindRecipes(request);
                        WriteLog("Запрос от " + who + " (" + DateTime.Now + "): " + request);
                    }
                    else
                    {
                        int minutes = (int)Math.Ceiling(wait.TotalMinutes);
                        answer = "Превышен лимит запросов (" + maxRequests + " за " + period.TotalMinutes + " мин.). Повторите через " + minutes + " мин.";
                        WriteLog("Лимит превышен: " + who + " (" + DateTime.Now + ")");
                    }
                    byte[] response = Encoding.UTF8.GetBytes(answer);
                    var segmentS = new ArraySegment<byte>(response, 0, response.Length);
                    await client.SendAsync(segmentS, SocketFlags.None);
                }
            }
            catch (Exception e)
            {
                WriteLog(who + ": " + e.Message);
            }
            finally
            {
                client.Close();
                WriteLog("Отключился: " + who + " (" + DateTime.Now + ")");
            }
        }

        void WriteLog(string text)
        {
            lock (locker)
            {
                File.AppendAllText("log.txt", text + Environment.NewLine, Encoding.UTF8);
            }
            try
            {
                BeginInvoke(new Action(() => textBox2.AppendText(text + Environment.NewLine)));
            }
            catch (Exception)
            {
            }
        }
    }
}
