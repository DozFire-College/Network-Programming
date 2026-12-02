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
        Client client = new Client();

        public Form1()
        {
            InitializeComponent();
            comboBox1.Items.AddRange(Currencies.List);
            comboBox2.Items.AddRange(Currencies.List);
            comboBox1.SelectedIndex = 0;
            comboBox2.SelectedIndex = 1;
            client.Answer += Client_Answer;
            client.Error += Client_Error;
            client.Closed += Client_Closed;
            SetConnected(false);
        }

        delegate void AppendText(string text, Color color);

        void AppendTextProc(string text, Color color)
        {
            richTextBox1.SelectionStart = richTextBox1.TextLength;
            richTextBox1.SelectionLength = 0;
            richTextBox1.SelectionColor = color;
            richTextBox1.AppendText("[" + DateTime.Now.ToLongTimeString() + "] " + text + Environment.NewLine);
            richTextBox1.SelectionColor = richTextBox1.ForeColor;
            richTextBox1.ScrollToCaret();
        }

        void SetConnected(bool value)
        {
            button1.Enabled = !value;
            button2.Enabled = value;
            button3.Enabled = value;
            textBox1.Enabled = !value;
            textBox2.Enabled = !value;
            textBox3.Enabled = !value;
            textBox4.Enabled = !value;
        }

        void ShowClosed(string reason)
        {
            SetConnected(false);
            label8.Text = "Не подключено";
            label8.ForeColor = Color.Red;
            AppendTextProc(reason, Color.Red);
            MessageBox.Show(reason, "Соединение закрыто", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Client_Answer(string text)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new AppendText(AppendTextProc), text, Color.Black);
        }

        private void Client_Error(string text)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new AppendText(AppendTextProc), text, Color.DarkOrange);
        }

        private void Client_Closed(string reason)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new Action<string>(ShowClosed), reason);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!int.TryParse(textBox2.Text, out port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Неверный порт");
                return;
            }
            if (textBox3.Text.Trim() == "" || textBox4.Text == "")
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }
            string error;
            try
            {
                error = client.Connect(textBox1.Text.Trim(), port, textBox3.Text.Trim(), textBox4.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться: " + ex.Message);
                return;
            }
            if (error != null)
            {
                AppendTextProc(error, Color.Red);
                MessageBox.Show(error, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            SetConnected(true);
            label8.Text = "Подключено как " + client.Login + ", максимум запросов: " + client.MaxRequests;
            label8.ForeColor = Color.Green;
            AppendTextProc("Подключено к серверу", Color.Gray);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            client.Disconnect();
            SetConnected(false);
            label8.Text = "Не подключено";
            label8.ForeColor = Color.Black;
            AppendTextProc("Отключено от сервера", Color.Gray);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            string from = comboBox1.Text.Trim();
            string to = comboBox2.Text.Trim();
            if (from == "" || to == "")
            {
                MessageBox.Show("Укажите обе валюты");
                return;
            }
            client.Request(from, to);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            client.Disconnect();
        }
    }
}
