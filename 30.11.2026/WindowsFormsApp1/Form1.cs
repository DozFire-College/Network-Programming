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
        Dictionary<string, RichTextBox> chats = new Dictionary<string, RichTextBox>();
        int port = 4570;

        public Form1()
        {
            InitializeComponent();
            textBox2.Text = Environment.UserName;
            tabPage1.Tag = "";
            chats.Add("", richTextBox1);
            client.LoggedIn += Client_LoggedIn;
            client.Error += Client_Error;
            client.Kicked += Client_Kicked;
            client.StatusChanged += Client_StatusChanged;
            client.MessageReceived += Client_MessageReceived;
            client.PrivateReceived += Client_PrivateReceived;
            client.RoomMessageReceived += Client_RoomMessageReceived;
            client.RoomSystemReceived += Client_RoomSystemReceived;
            client.SystemReceived += Client_SystemReceived;
            client.InfoReceived += Client_InfoReceived;
            client.UsersChanged += Client_UsersChanged;
            client.RoomsChanged += Client_RoomsChanged;
            client.Joined += Client_Joined;
            client.Left += Client_Left;
            SetLogged(false);
        }

        void RunOnForm(Delegate d, params object[] args)
        {
            if (IsHandleCreated && !IsDisposed)
                BeginInvoke(d, args);
        }

        void AddText(string key, string text, Color color)
        {
            RichTextBox box;
            if (!chats.TryGetValue(key, out box))
                return;
            box.SelectionStart = box.TextLength;
            box.SelectionLength = 0;
            box.SelectionColor = color;
            box.AppendText("[" + DateTime.Now.ToLongTimeString() + "] " + text + Environment.NewLine);
            box.SelectionColor = box.ForeColor;
            box.ScrollToCaret();
            TabPage page = box.Parent as TabPage;
            if (page != null && page != tabControl1.SelectedTab && !page.Text.EndsWith(" *"))
                page.Text += " *";
        }

        TabPage OpenTab(string key, string title)
        {
            RichTextBox box;
            if (chats.TryGetValue(key, out box))
                return (TabPage)box.Parent;
            TabPage page = new TabPage(title);
            page.Tag = key;
            box = new RichTextBox();
            box.Dock = DockStyle.Fill;
            box.ReadOnly = true;
            box.BackColor = SystemColors.Window;
            page.Controls.Add(box);
            tabControl1.TabPages.Add(page);
            chats.Add(key, box);
            return page;
        }

        void CloseTab(string key)
        {
            RichTextBox box;
            if (key == "" || !chats.TryGetValue(key, out box))
                return;
            chats.Remove(key);
            TabPage page = (TabPage)box.Parent;
            tabControl1.TabPages.Remove(page);
            page.Dispose();
        }

        string CurrentKey()
        {
            if (tabControl1.SelectedTab == null)
                return "";
            return (string)tabControl1.SelectedTab.Tag;
        }

        void SetLogged(bool value)
        {
            textBox1.Enabled = !value;
            textBox2.Enabled = !value;
            textBox3.Enabled = !value;
            button1.Enabled = !value;
            button2.Enabled = !value;
            button3.Enabled = value;
            button4.Enabled = value;
            button5.Enabled = value;
            button6.Enabled = value;
            button7.Enabled = value;
            button8.Enabled = value;
            button9.Enabled = value;
            textBox5.Enabled = value;
        }

        void ClearAll()
        {
            SetLogged(false);
            foreach (string key in chats.Keys.ToList())
                CloseTab(key);
            listBox1.Items.Clear();
            listBox2.Items.Clear();
        }

        void ShowLoggedIn(string name)
        {
            SetLogged(true);
            label4.Text = "Вы вошли как " + name;
            label4.ForeColor = Color.Green;
            textBox3.Clear();
            AddText("", "Добро пожаловать в чат, " + name + "!", Color.Gray);
            textBox5.Focus();
        }

        void ShowError(string text)
        {
            ClearAll();
            label4.Text = "Не подключено";
            label4.ForeColor = Color.Black;
            MessageBox.Show(text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        void ShowKicked(string text)
        {
            ClearAll();
            label4.Text = text;
            label4.ForeColor = Color.Red;
            AddText("", text, Color.Red);
            MessageBox.Show(text, "Чат", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void ShowStatus(bool ok)
        {
            if (!client.IsLogged)
                return;
            if (ok)
            {
                label4.Text = "Вы вошли как " + client.Name;
                label4.ForeColor = Color.Green;
            }
            else
            {
                label4.Text = "Нет связи с сервером";
                label4.ForeColor = Color.DarkOrange;
            }
        }

        void ShowMessage(string from, string text)
        {
            AddText("", from + ": " + text, from == client.Name ? Color.Blue : Color.Black);
        }

        void ShowPrivate(string from, string to, string text)
        {
            string other = from == client.Name ? to : from;
            OpenTab("@" + other, "Лично: " + other);
            AddText("@" + other, from + ": " + text, from == client.Name ? Color.Blue : Color.Purple);
        }

        void ShowRoomMessage(string room, string from, string text)
        {
            AddText("#" + room, from + ": " + text, from == client.Name ? Color.Blue : Color.Black);
        }

        void ShowRoomSystem(string room, string text)
        {
            AddText("#" + room, text, Color.Gray);
        }

        void ShowSystem(string text)
        {
            AddText("", text, Color.Gray);
        }

        void ShowInfo(string text)
        {
            MessageBox.Show(text, "Чат", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void ShowUsers(List<string> list)
        {
            string selected = listBox1.SelectedItem as string;
            listBox1.Items.Clear();
            foreach (string name in list)
                listBox1.Items.Add(name);
            if (selected != null && listBox1.Items.Contains(selected))
                listBox1.SelectedItem = selected;
        }

        void ShowRooms(List<RoomInfo> list)
        {
            RoomInfo selected = listBox2.SelectedItem as RoomInfo;
            listBox2.Items.Clear();
            foreach (RoomInfo r in list)
            {
                listBox2.Items.Add(r);
                if (selected != null && r.Name == selected.Name)
                    listBox2.SelectedItem = r;
            }
        }

        void ShowJoined(string room)
        {
            TabPage page = OpenTab("#" + room, "Комната: " + room);
            tabControl1.SelectedTab = page;
            AddText("#" + room, "Вы вошли в комнату " + room, Color.Gray);
            textBox5.Focus();
        }

        void ShowLeft(string room)
        {
            CloseTab("#" + room);
            AddText("", "Вы вышли из комнаты " + room, Color.Gray);
        }

        private void Client_LoggedIn(string name)
        {
            RunOnForm(new Action<string>(ShowLoggedIn), name);
        }

        private void Client_Error(string text)
        {
            RunOnForm(new Action<string>(ShowError), text);
        }

        private void Client_Kicked(string text)
        {
            RunOnForm(new Action<string>(ShowKicked), text);
        }

        private void Client_StatusChanged(bool ok)
        {
            RunOnForm(new Action<bool>(ShowStatus), ok);
        }

        private void Client_MessageReceived(string from, string text)
        {
            RunOnForm(new Action<string, string>(ShowMessage), from, text);
        }

        private void Client_PrivateReceived(string from, string to, string text)
        {
            RunOnForm(new Action<string, string, string>(ShowPrivate), from, to, text);
        }

        private void Client_RoomMessageReceived(string room, string from, string text)
        {
            RunOnForm(new Action<string, string, string>(ShowRoomMessage), room, from, text);
        }

        private void Client_RoomSystemReceived(string room, string text)
        {
            RunOnForm(new Action<string, string>(ShowRoomSystem), room, text);
        }

        private void Client_SystemReceived(string text)
        {
            RunOnForm(new Action<string>(ShowSystem), text);
        }

        private void Client_InfoReceived(string text)
        {
            RunOnForm(new Action<string>(ShowInfo), text);
        }

        private void Client_UsersChanged(List<string> list)
        {
            RunOnForm(new Action<List<string>>(ShowUsers), list);
        }

        private void Client_RoomsChanged(List<RoomInfo> list)
        {
            RunOnForm(new Action<List<RoomInfo>>(ShowRooms), list);
        }

        private void Client_Joined(string room)
        {
            RunOnForm(new Action<string>(ShowJoined), room);
        }

        private void Client_Left(string room)
        {
            RunOnForm(new Action<string>(ShowLeft), room);
        }

        void Connect(bool register)
        {
            string name = Client.Clean(textBox2.Text);
            if (name == "")
            {
                MessageBox.Show("Введите логин");
                return;
            }
            if (textBox3.Text == "")
            {
                MessageBox.Show("Введите пароль");
                return;
            }
            try
            {
                if (register)
                    client.Register(textBox1.Text.Trim(), port, name, textBox3.Text);
                else
                    client.Login(textBox1.Text.Trim(), port, name, textBox3.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка подключения: " + ex.Message);
                return;
            }
            button1.Enabled = false;
            button2.Enabled = false;
            label4.Text = "Подключение...";
            label4.ForeColor = Color.Black;
        }

        void Send()
        {
            string text = textBox5.Text.Trim();
            if (text == "")
                return;
            string key = CurrentKey();
            if (key == "")
                client.SendMessage(text);
            else if (key.StartsWith("@"))
                client.SendPrivate(key.Substring(1), text);
            else if (key.StartsWith("#"))
                client.SendRoom(key.Substring(1), text);
            textBox5.Clear();
            textBox5.Focus();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Connect(false);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Connect(true);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            client.Logout();
            ClearAll();
            label4.Text = "Не подключено";
            label4.ForeColor = Color.Black;
            AddText("", "Вы вышли из чата", Color.Gray);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            string name = listBox1.SelectedItem as string;
            if (name == null)
            {
                MessageBox.Show("Выберите пользователя");
                return;
            }
            if (name == client.Name)
            {
                MessageBox.Show("Нельзя написать самому себе");
                return;
            }
            tabControl1.SelectedTab = OpenTab("@" + name, "Лично: " + name);
            textBox5.Focus();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            RoomInfo r = listBox2.SelectedItem as RoomInfo;
            if (r == null)
            {
                MessageBox.Show("Выберите комнату");
                return;
            }
            RichTextBox box;
            if (chats.TryGetValue("#" + r.Name, out box))
                tabControl1.SelectedTab = (TabPage)box.Parent;
            else
                client.JoinRoom(r.Name);
        }

        private void button6_Click(object sender, EventArgs e)
        {
            string key = CurrentKey();
            string room = null;
            if (key.StartsWith("#"))
                room = key.Substring(1);
            else
            {
                RoomInfo r = listBox2.SelectedItem as RoomInfo;
                if (r != null && chats.ContainsKey("#" + r.Name))
                    room = r.Name;
            }
            if (room == null)
            {
                MessageBox.Show("Откройте вкладку комнаты, из которой хотите выйти");
                return;
            }
            client.LeaveRoom(room);
        }

        private void button7_Click(object sender, EventArgs e)
        {
            string name = Client.Clean(textBox4.Text);
            if (name == "")
            {
                MessageBox.Show("Введите название комнаты");
                return;
            }
            client.CreateRoom(name, (int)numericUpDown1.Value);
            textBox4.Clear();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            Send();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            string key = CurrentKey();
            if (key == "")
                MessageBox.Show("Общий чат закрыть нельзя");
            else if (key.StartsWith("#"))
                client.LeaveRoom(key.Substring(1));
            else
                CloseTab(key);
        }

        private void textBox5_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Send();
            }
        }

        private void listBox1_DoubleClick(object sender, EventArgs e)
        {
            button4_Click(sender, e);
        }

        private void listBox2_DoubleClick(object sender, EventArgs e)
        {
            button5_Click(sender, e);
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            TabPage page = tabControl1.SelectedTab;
            if (page != null && page.Text.EndsWith(" *"))
                page.Text = page.Text.Substring(0, page.Text.Length - 2);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            client.Logout();
        }
    }
}
