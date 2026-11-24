using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        Socket client;

        public Form1()
        {
            InitializeComponent();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            int port;
            if (!int.TryParse(textBox2.Text, out port))
            {
                MessageBox.Show("Порт должен быть числом");
                return;
            }
            button1.Enabled = false;
            try
            {
                await Connect(textBox1.Text, port);
                SetConnected(true);
                textBox4.AppendText("Подключено к серверу." + Environment.NewLine);
            }
            catch (SocketException ex)
            {
                button1.Enabled = true;
                MessageBox.Show(ex.SocketErrorCode + ": " + ex.Message);
            }
            catch (FormatException)
            {
                button1.Enabled = true;
                MessageBox.Show("Неверный IP адрес");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Disconnect();
            SetConnected(false);
            textBox4.AppendText("Отключено от сервера." + Environment.NewLine);
        }

        private async void button3_Click(object sender, EventArgs e)
        {
            string text = textBox3.Text.Trim();
            if (text.Length == 0)
            {
                MessageBox.Show("Введите список продуктов");
                return;
            }
            button3.Enabled = false;
            try
            {
                string answer = await Request(text);
                textBox4.AppendText("Запрос: " + text + Environment.NewLine);
                textBox4.AppendText(answer + Environment.NewLine + Environment.NewLine);
            }
            catch (SocketException ex)
            {
                MessageBox.Show(ex.SocketErrorCode + ": " + ex.Message);
                client.Close();
                client = null;
                SetConnected(false);
                textBox4.AppendText("Соединение с сервером потеряно." + Environment.NewLine);
            }
            if (client != null)
                button3.Enabled = true;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }

        void SetConnected(bool value)
        {
            button1.Enabled = !value;
            textBox1.Enabled = !value;
            textBox2.Enabled = !value;
            button2.Enabled = value;
            button3.Enabled = value;
        }

        async Task Connect(string ip, int port)
        {
            client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await client.ConnectAsync(new IPEndPoint(IPAddress.Parse(ip), port));
            }
            catch (Exception)
            {
                client.Close();
                client = null;
                throw;
            }
        }

        async Task<string> Request(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            var segmentS = new ArraySegment<byte>(data, 0, data.Length);
            await client.SendAsync(segmentS, SocketFlags.None);
            var buffer = new byte[8192];
            var segmentR = new ArraySegment<byte>(buffer, 0, buffer.Length);
            int recive = await client.ReceiveAsync(segmentR, SocketFlags.None);
            if (recive == 0)
                throw new SocketException((int)SocketError.ConnectionReset);
            return Encoding.UTF8.GetString(buffer, 0, recive);
        }

        void Disconnect()
        {
            if (client == null)
                return;
            try
            {
                client.Send(Encoding.UTF8.GetBytes("exit"));
                client.Shutdown(SocketShutdown.Both);
            }
            catch (SocketException)
            {
            }
            finally
            {
                client.Close();
                client = null;
            }
        }
    }
}
