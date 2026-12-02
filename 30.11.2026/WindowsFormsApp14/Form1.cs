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
        Server server = new Server(4570);

        public Form1()
        {
            InitializeComponent();
        }

        delegate void AppendText(string text);

        void AppendTextProc(string text)
        {
            textBox1.AppendText("[" + DateTime.Now.ToLongTimeString() + "] " + text + Environment.NewLine);
        }

        void AddViolation(ViolationInfo v)
        {
            listBox4.Items.Add(v);
            listBox4.TopIndex = listBox4.Items.Count - 1;
        }

        void RefreshLists()
        {
            ClientInfo selected1 = listBox1.SelectedItem as ClientInfo;
            listBox1.Items.Clear();
            foreach (ClientInfo c in server.GetClients())
            {
                listBox1.Items.Add(c);
                if (selected1 != null && c.Name == selected1.Name)
                    listBox1.SelectedItem = c;
            }
            UserInfo selected2 = listBox2.SelectedItem as UserInfo;
            listBox2.Items.Clear();
            foreach (UserInfo u in server.GetUsers())
            {
                listBox2.Items.Add(u);
                if (selected2 != null && u.Name == selected2.Name)
                    listBox2.SelectedItem = u;
            }
        }

        void RefreshWords()
        {
            listBox3.Items.Clear();
            foreach (string w in server.GetWords())
                listBox3.Items.Add(w);
        }

        void SelectUser(string name)
        {
            foreach (UserInfo u in listBox2.Items)
            {
                if (u.Name == name)
                {
                    listBox2.SelectedItem = u;
                    return;
                }
            }
        }

        string GetSelectedUser()
        {
            UserInfo u = listBox2.SelectedItem as UserInfo;
            if (u == null)
            {
                MessageBox.Show("Выберите пользователя в списке всех пользователей");
                return null;
            }
            return u.Name;
        }

        private void Server_Log(string text)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new AppendText(AppendTextProc), text);
        }

        private void Server_ClientsChanged()
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new MethodInvoker(RefreshLists));
        }

        private void Server_Violation(ViolationInfo v)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(new Action<ViolationInfo>(AddViolation), v);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            server.Log += Server_Log;
            server.ClientsChanged += Server_ClientsChanged;
            server.Violation += Server_Violation;
            RefreshWords();
            RefreshLists();
            try
            {
                server.Start();
                label1.Text = "Сервер запущен, порт " + server.Port;
                label1.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                label1.Text = "Сервер не запущен";
                label1.ForeColor = Color.Red;
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            server.Log -= Server_Log;
            server.ClientsChanged -= Server_ClientsChanged;
            server.Violation -= Server_Violation;
            server.Stop();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string name = GetSelectedUser();
            if (name == null)
                return;
            if (MessageBox.Show("Удалить пользователя " + name + " навсегда?", "Удаление", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            server.Delete(name);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string name = GetSelectedUser();
            if (name == null)
                return;
            server.Ban(name, (int)numericUpDown1.Value);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            string name = GetSelectedUser();
            if (name == null)
                return;
            server.Unban(name);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (!server.AddWord(textBox2.Text))
            {
                MessageBox.Show("Слово пустое или уже есть в списке");
                return;
            }
            textBox2.Clear();
            RefreshWords();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            string word = listBox3.SelectedItem as string;
            if (word == null)
            {
                MessageBox.Show("Выберите слово");
                return;
            }
            server.RemoveWord(word);
            RefreshWords();
        }

        private void button6_Click(object sender, EventArgs e)
        {
            listBox4.Items.Clear();
        }

        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            ClientInfo c = listBox1.SelectedItem as ClientInfo;
            if (c != null)
                SelectUser(c.Name);
        }

        private void listBox4_SelectedIndexChanged(object sender, EventArgs e)
        {
            ViolationInfo v = listBox4.SelectedItem as ViolationInfo;
            if (v != null)
                SelectUser(v.Name);
        }

        private void textBox2_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                button4_Click(sender, e);
            }
        }
    }
}
