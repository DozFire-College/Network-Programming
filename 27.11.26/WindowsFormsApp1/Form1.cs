using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        HelloClient helloClient = new HelloClient();
        TimeClient timeClient = new TimeClient();
        ChatClient chatClient = new ChatClient();
        Random rnd = new Random();

        public Form1()
        {
            InitializeComponent();
            chatClient.MessageReceived += ChatClient_MessageReceived;
            chatClient.Disconnected += ChatClient_Disconnected;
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

        private async void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox2.Text, out port))
                return;
            string host = textBox1.Text.Trim();
            string text = textBox3.Text;
            button1.Enabled = false;
            try
            {
                string answer = await Task.Run(() => helloClient.Send(host, port, text));
                textBox4.AppendText("В " + DateTime.Now.ToShortTimeString() + " от " + helloClient.ServerIp + " получена строка: " + answer + Environment.NewLine);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
            button1.Enabled = true;
        }

        private async void button2_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox6.Text, out port))
                return;
            string host = textBox5.Text.Trim();
            bool date = radioButton1.Checked;
            button2.Enabled = false;
            try
            {
                string answer;
                if (date)
                    answer = await Task.Run(() => timeClient.GetDate(host, port));
                else
                    answer = await Task.Run(() => timeClient.GetTime(host, port));
                textBox7.AppendText("В " + DateTime.Now.ToShortTimeString() + " от " + timeClient.ServerIp + " получен ответ. " + (date ? "Дата: " : "Время: ") + answer + Environment.NewLine);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
            button2.Enabled = true;
        }

        bool IsComputer()
        {
            return radioButton4.Checked;
        }

        void AddChat(string text)
        {
            textBox10.AppendText("[" + DateTime.Now.ToLongTimeString() + "] " + text + Environment.NewLine);
        }

        void SetChat(bool on)
        {
            textBox11.Enabled = on && !IsComputer();
            button4.Enabled = on && !IsComputer();
            button5.Enabled = on;
        }

        void StartTimer()
        {
            timer1.Interval = rnd.Next(1000, 3000);
            timer1.Start();
        }

        void SendMessage(string text)
        {
            if (!chatClient.IsConnected)
                return;
            chatClient.Send(text);
            AddChat("Клиент: " + text);
        }

        void ShowMessage(string text)
        {
            AddChat("Сервер: " + text);
            if (!ChatClient.IsBye(text) && IsComputer())
                StartTimer();
        }

        void ShowDisconnected()
        {
            timer1.Stop();
            SetChat(false);
            button3.Enabled = true;
            textBox8.Enabled = true;
            textBox9.Enabled = true;
            groupBox2.Enabled = true;
            label8.Text = "Не подключено";
            AddChat("Соединение закрыто");
        }

        private void ChatClient_MessageReceived(string text)
        {
            if (CanInvoke())
                BeginInvoke(new Action<string>(ShowMessage), text);
        }

        private void ChatClient_Disconnected()
        {
            if (CanInvoke())
                BeginInvoke(new MethodInvoker(ShowDisconnected));
        }

        private async void button3_Click(object sender, EventArgs e)
        {
            int port;
            if (!GetPort(textBox9.Text, out port))
                return;
            string host = textBox8.Text.Trim();
            button3.Enabled = false;
            try
            {
                await Task.Run(() => chatClient.Connect(host, port));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к серверу: " + ex.Message);
                button3.Enabled = true;
                return;
            }
            textBox8.Enabled = false;
            textBox9.Enabled = false;
            groupBox2.Enabled = false;
            label8.Text = "Подключено к серверу " + host + ":" + port;
            AddChat("Подключено к серверу");
            SetChat(true);
            if (IsComputer())
                StartTimer();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string text = textBox11.Text.Trim();
            if (text == "")
                return;
            SendMessage(text);
            textBox11.Clear();
            textBox11.Focus();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            timer1.Stop();
            SendMessage("Bye");
        }

        private void textBox11_KeyDown(object sender, KeyEventArgs e)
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
            chatClient.MessageReceived -= ChatClient_MessageReceived;
            chatClient.Disconnected -= ChatClient_Disconnected;
            if (chatClient.IsConnected)
                chatClient.Send("Bye");
            chatClient.Disconnect();
        }
    }
}
