using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp15
{
    public partial class Form1 : Form
    {
        HelloServer helloServer = new HelloServer();
        TimeServer timeServer = new TimeServer();
        ChatServer chatServer = new ChatServer();
        Random rnd = new Random();

        public Form1()
        {
            InitializeComponent();
            helloServer.Received += HelloServer_Received;
            timeServer.Received += TimeServer_Received;
            chatServer.Connected += ChatServer_Connected;
            chatServer.MessageReceived += ChatServer_MessageReceived;
            chatServer.Disconnected += ChatServer_Disconnected;
            SetChat(false);
        }

        bool CanInvoke()
        {
            return IsHandleCreated && !IsDisposed;
        }

        bool GetPort(string text, out int port)
        {
            if (int.TryParse(text, out port) && port > 0 && port < 65536)
                return true;
            MessageBox.Show("Неверный номер порта");
            return false;
        }

        void ShowHello(string ip, string text)
        {
            textBox3.AppendText("В " + DateTime.Now.ToShortTimeString() + " от " + ip + " получена строка: " + text + Environment.NewLine);
        }

        private void HelloServer_Received(string ip, string text)
        {
            if (CanInvoke())
                BeginInvoke(new Action<string, string>(ShowHello), ip, text);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox1.Text, out port))
                return;
            helloServer.Answer = textBox2.Text;
            try
            {
                helloServer.Start(port);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
                return;
            }
            button1.Enabled = false;
            textBox1.Enabled = false;
            textBox3.AppendText("Сервер запущен, порт " + port + Environment.NewLine);
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            helloServer.Answer = textBox2.Text;
        }

        void ShowTime(string ip, string request, string answer)
        {
            string name = request;
            if (request == "DATE")
                name = "дата";
            else if (request == "TIME")
                name = "время";
            textBox5.AppendText("В " + DateTime.Now.ToShortTimeString() + " от " + ip + " получен запрос: " + name + ", отправлен ответ: " + answer + Environment.NewLine);
        }

        private void TimeServer_Received(string ip, string request, string answer)
        {
            if (CanInvoke())
                BeginInvoke(new Action<string, string, string>(ShowTime), ip, request, answer);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox4.Text, out port))
                return;
            try
            {
                timeServer.Start(port);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
                return;
            }
            button2.Enabled = false;
            textBox4.Enabled = false;
            textBox5.AppendText("Сервер запущен, порт " + port + Environment.NewLine);
        }

        bool IsComputer()
        {
            return radioButton2.Checked;
        }

        void AddChat(string text)
        {
            textBox7.AppendText("[" + DateTime.Now.ToLongTimeString() + "] " + text + Environment.NewLine);
        }

        void SetChat(bool on)
        {
            textBox8.Enabled = on && !IsComputer();
            button4.Enabled = on && !IsComputer();
            button5.Enabled = on;
        }

        void SendMessage(string text)
        {
            if (!chatServer.IsConnected)
                return;
            chatServer.Send(text);
            AddChat("Сервер: " + text);
        }

        void ShowConnected(string ip)
        {
            groupBox1.Enabled = false;
            label5.Text = "Подключен клиент " + ip;
            AddChat("Клиент " + ip + " подключился");
            SetChat(true);
        }

        void ShowMessage(string text)
        {
            AddChat("Клиент: " + text);
            if (!ChatServer.IsBye(text) && IsComputer())
            {
                timer1.Interval = rnd.Next(1000, 3000);
                timer1.Start();
            }
        }

        void ShowDisconnected()
        {
            timer1.Stop();
            SetChat(false);
            groupBox1.Enabled = true;
            label5.Text = "Ожидание подключения...";
            AddChat("Соединение закрыто");
        }

        private void ChatServer_Connected(string ip)
        {
            if (CanInvoke())
                BeginInvoke(new Action<string>(ShowConnected), ip);
        }

        private void ChatServer_MessageReceived(string text)
        {
            if (CanInvoke())
                BeginInvoke(new Action<string>(ShowMessage), text);
        }

        private void ChatServer_Disconnected()
        {
            if (CanInvoke())
                BeginInvoke(new MethodInvoker(ShowDisconnected));
        }

        private void button3_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox6.Text, out port))
                return;
            try
            {
                chatServer.Start(port);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
                return;
            }
            button3.Enabled = false;
            textBox6.Enabled = false;
            label5.Text = "Ожидание подключения...";
            AddChat("Сервер запущен, порт " + port);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string text = textBox8.Text.Trim();
            if (text == "")
                return;
            SendMessage(text);
            textBox8.Clear();
            textBox8.Focus();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            timer1.Stop();
            SendMessage("Bye");
        }

        private void textBox8_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                button4.PerformClick();
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();
            SendMessage(Bot.Answer());
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            helloServer.Received -= HelloServer_Received;
            timeServer.Received -= TimeServer_Received;
            chatServer.Connected -= ChatServer_Connected;
            chatServer.MessageReceived -= ChatServer_MessageReceived;
            chatServer.Disconnected -= ChatServer_Disconnected;
            if (chatServer.IsConnected)
                chatServer.Send("Bye");
            helloServer.Stop();
            timeServer.Stop();
            chatServer.Stop();
        }
    }
}
