using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp14
{
    public partial class Form1 : Form
    {
        Server server = new Server();

        public Form1()
        {
            InitializeComponent();
            server.MaxRequests = (int)numericUpDown1.Value;
            server.MaxClients = (int)numericUpDown2.Value;
            label9.Text = "Валюты: " + string.Join(", ", Rates.Names);
            server.LoadUsers();
            RefreshUsers();
            button2.Enabled = false;
        }

        delegate void AppendText(string text);

        void AppendTextProc(string text)
        {
            textBox2.AppendText(text + Environment.NewLine);
        }

        void RefreshClients()
        {
            listBox1.Items.Clear();
            foreach (ClientInfo c in server.GetClients())
                listBox1.Items.Add(c);
        }

        void RefreshUsers()
        {
            listBox2.Items.Clear();
            foreach (string name in server.GetUsers())
                listBox2.Items.Add(name);
        }

        private void Server_Log(string text)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new AppendText(AppendTextProc), text);
        }

        private void Server_ClientsChanged()
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new MethodInvoker(RefreshClients));
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            server.Log += Server_Log;
            server.ClientsChanged += Server_ClientsChanged;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            server.Log -= Server_Log;
            server.ClientsChanged -= Server_ClientsChanged;
            server.Stop();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!int.TryParse(textBox1.Text, out port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Неверный порт");
                return;
            }
            try
            {
                server.Start(port);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
                return;
            }
            button1.Enabled = false;
            button2.Enabled = true;
            textBox1.Enabled = false;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            server.Stop();
            button1.Enabled = true;
            button2.Enabled = false;
            textBox1.Enabled = true;
        }

        private void numericUpDown1_ValueChanged(object sender, EventArgs e)
        {
            server.MaxRequests = (int)numericUpDown1.Value;
        }

        private void numericUpDown2_ValueChanged(object sender, EventArgs e)
        {
            server.MaxClients = (int)numericUpDown2.Value;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            string login = textBox3.Text.Trim();
            string password = textBox4.Text;
            if (login == "" || password == "")
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }
            if (login.Contains("|") || password.Contains("|"))
            {
                MessageBox.Show("Логин и пароль не должны содержать символ |");
                return;
            }
            if (!server.AddUser(login, password))
            {
                MessageBox.Show("Такой пользователь уже существует");
                return;
            }
            RefreshUsers();
            textBox3.Clear();
            textBox4.Clear();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string login = listBox2.SelectedItem as string;
            if (login == null)
            {
                MessageBox.Show("Выберите пользователя");
                return;
            }
            server.RemoveUser(login);
            RefreshUsers();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            textBox2.Clear();
        }
    }
}
