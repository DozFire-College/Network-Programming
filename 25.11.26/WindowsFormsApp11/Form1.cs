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
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp11
{
    public partial class Form1 : Form
    {
        TcpListener server;
        TcpClient client;
        StreamReader reader;
        StreamWriter writer;
        Thread listen;
        Random rnd = new Random();

        string[] figures = { "Камень", "Ножницы", "Бумага" };
        int games = 3;
        int rounds = 5;

        string myType = "Человек";
        string otherType = "";
        bool inGame = false;
        bool waitDraw = false;
        int game = 0;
        int round = 0;
        string myMove = "";
        string otherMove = "";
        int myRoundWins = 0;
        int otherRoundWins = 0;
        int myGameWins = 0;
        int otherGameWins = 0;
        DateTime gameStart;
        List<string> gameResults = new List<string>();
        Dictionary<string, int> count = new Dictionary<string, int>();

        public Form1()
        {
            InitializeComponent();
            SetButtons(false);
        }

        delegate void ReceiveText(string text);

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                server = new TcpListener(IPAddress.Any, int.Parse(textBox1.Text));
                server.Start();
            }
            catch
            {
                MessageBox.Show("Не удалось запустить сервер");
                return;
            }
            if (radioButton2.Checked) myType = "Компьютер";
            else myType = "Человек";
            button1.Enabled = false;
            textBox1.Enabled = false;
            radioButton1.Enabled = false;
            radioButton2.Enabled = false;
            label2.Text = "Ожидание подключения...";
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
        }

        void Listener()
        {
            while (true)
            {
                try
                {
                    client = server.AcceptTcpClient();
                    NetworkStream stream = client.GetStream();
                    reader = new StreamReader(stream, Encoding.UTF8);
                    writer = new StreamWriter(stream, new UTF8Encoding(false));
                    writer.AutoFlush = true;
                    this.Invoke(new ReceiveText(ReceiveProc), "CONNECT");
                    while (true)
                    {
                        string text = reader.ReadLine();
                        if (text == null) break;
                        this.Invoke(new ReceiveText(ReceiveProc), text);
                    }
                }
                catch { }
                try
                {
                    client.Close();
                    this.Invoke(new ReceiveText(ReceiveProc), "DISCONNECT");
                }
                catch { }
            }
        }

        void Send(string text)
        {
            try
            {
                writer.WriteLine(text);
            }
            catch { }
        }

        void ReceiveProc(string text)
        {
            string[] parts = text.Split('|');
            if (parts[0] == "CONNECT")
            {
                label2.Text = "Клиент подключился";
                Send("TYPE|" + myType);
            }
            else if (parts[0] == "TYPE")
            {
                otherType = parts[1];
                label2.Text = "Режим: " + GetMode();
                StartMatch();
            }
            else if (parts[0] == "DISCONNECT")
            {
                timer1.Stop();
                SetButtons(false);
                if (inGame) label5.Text = "Соперник отключился";
                inGame = false;
                waitDraw = false;
                label2.Text = "Клиент отключился. Ожидание подключения...";
            }
            else if (!inGame)
            {
                return;
            }
            else if (parts[0] == "MOVE")
            {
                if (int.Parse(parts[1]) != game) return;
                otherMove = parts[2];
                label7.Text = "Соперник сделал ход";
                CheckRound();
            }
            else if (parts[0] == "DRAW")
            {
                if (int.Parse(parts[1]) != game) return;
                if (waitDraw)
                {
                    EndGame("Ничья (по соглашению)");
                    return;
                }
                bool yes;
                if (myType == "Компьютер") yes = rnd.Next(2) == 0;
                else yes = MessageBox.Show("Соперник предлагает ничью. Согласиться?", "Ничья", MessageBoxButtons.YesNo) == DialogResult.Yes;
                if (yes)
                {
                    Send("DRAWYES");
                    EndGame("Ничья (по соглашению)");
                }
                else
                {
                    Send("DRAWNO");
                }
            }
            else if (parts[0] == "DRAWYES")
            {
                if (waitDraw) EndGame("Ничья (по соглашению)");
            }
            else if (parts[0] == "DRAWNO")
            {
                if (!waitDraw) return;
                waitDraw = false;
                label7.Text = "Соперник отказался от ничьей";
                if (myMove == "") SetButtons(true);
            }
            else if (parts[0] == "LOSE")
            {
                if (int.Parse(parts[1]) == game) EndGame("Победа (соперник сдался)");
            }
        }

        string GetMode()
        {
            if (myType == otherType) return myType + "-" + myType.ToLower();
            return "Человек-компьютер";
        }

        void SetButtons(bool on)
        {
            button2.Enabled = on;
            button3.Enabled = on;
            button4.Enabled = on;
            button5.Enabled = on;
            button6.Enabled = on;
        }

        void ShowState()
        {
            label3.Text = "Игра: " + game + " из " + games + "     Раунд: " + round + " из " + rounds;
            label4.Text = "Счет в игре: " + myRoundWins + ":" + otherRoundWins + "     Счет в матче: " + myGameWins + ":" + otherGameWins;
        }

        void StartMatch()
        {
            inGame = true;
            game = 0;
            myGameWins = 0;
            otherGameWins = 0;
            gameResults.Clear();
            count.Clear();
            foreach (string f in figures) count.Add(f, 0);
            textBox2.Clear();
            label5.Text = "Результат: -";
            StartGame();
        }

        void StartGame()
        {
            game++;
            round = 0;
            myRoundWins = 0;
            otherRoundWins = 0;
            myMove = "";
            otherMove = "";
            waitDraw = false;
            gameStart = DateTime.Now;
            textBox2.AppendText("Игра " + game + "\r\n");
            NextRound();
        }

        void NextRound()
        {
            round++;
            label6.Text = "Ваш ход: -";
            label7.Text = "Соперник думает...";
            ShowState();
            if (myType == "Компьютер") timer1.Start();
            else SetButtons(true);
        }

        void MakeMove(string figure)
        {
            if (!inGame || myMove != "") return;
            myMove = figure;
            SetButtons(false);
            label6.Text = "Ваш ход: " + figure;
            Send("MOVE|" + game + "|" + figure);
            CheckRound();
        }

        int Winner(string a, string b)
        {
            if (a == b) return 0;
            if ((a == "Камень" && b == "Ножницы") || (a == "Ножницы" && b == "Бумага") || (a == "Бумага" && b == "Камень")) return 1;
            return 2;
        }

        void CheckRound()
        {
            if (myMove == "" || otherMove == "") return;
            string result;
            int w = Winner(myMove, otherMove);
            if (w == 0)
            {
                result = "Ничья";
            }
            else if (w == 1)
            {
                result = "Победа";
                myRoundWins++;
            }
            else
            {
                result = "Поражение";
                otherRoundWins++;
            }
            count[myMove]++;
            count[otherMove]++;
            textBox2.AppendText("  Раунд " + round + ": вы - " + myMove + ", соперник - " + otherMove + ". " + result + "\r\n");
            label7.Text = "Ход соперника: " + otherMove;
            myMove = "";
            otherMove = "";
            if (round == rounds) EndGame("");
            else NextRound();
        }

        void EndGame(string result)
        {
            timer1.Stop();
            SetButtons(false);
            waitDraw = false;
            myMove = "";
            otherMove = "";
            if (result == "")
            {
                if (myRoundWins > otherRoundWins) result = "Победа";
                else if (myRoundWins < otherRoundWins) result = "Поражение";
                else result = "Ничья";
            }
            if (result.StartsWith("Победа")) myGameWins++;
            else if (result.StartsWith("Поражение")) otherGameWins++;
            TimeSpan time = DateTime.Now - gameStart;
            textBox2.AppendText("  Результат игры: " + result + " (" + myRoundWins + ":" + otherRoundWins + ")\r\n");
            textBox2.AppendText("  Длительность игры: " + time.ToString(@"mm\:ss") + "\r\n\r\n");
            gameResults.Add("Игра " + game + ": " + result);
            label5.Text = "Результат игры " + game + ": " + result;
            if (game == games) EndMatch();
            else StartGame();
        }

        void EndMatch()
        {
            inGame = false;
            ShowState();
            string result;
            if (myGameWins > otherGameWins) result = "Победа";
            else if (myGameWins < otherGameWins) result = "Поражение";
            else result = "Ничья";
            string popular = figures[0];
            string unpopular = figures[0];
            foreach (string f in figures)
            {
                if (count[f] > count[popular]) popular = f;
                if (count[f] < count[unpopular]) unpopular = f;
            }
            textBox2.AppendText("Итоги матча\r\n");
            foreach (string s in gameResults) textBox2.AppendText("  " + s + "\r\n");
            textBox2.AppendText("  Результат матча: " + result + " (" + myGameWins + ":" + otherGameWins + ")\r\n");
            textBox2.AppendText("  Самая популярная фигура: " + popular + " (" + count[popular] + ")\r\n");
            textBox2.AppendText("  Самая непопулярная фигура: " + unpopular + " (" + count[unpopular] + ")\r\n");
            label5.Text = "Результат матча: " + result;
            MessageBox.Show("Результат матча: " + result + " (" + myGameWins + ":" + otherGameWins + ")", "Игра окончена");
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            timer1.Stop();
            MakeMove(figures[rnd.Next(figures.Length)]);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            MakeMove("Камень");
        }

        private void button3_Click(object sender, EventArgs e)
        {
            MakeMove("Ножницы");
        }

        private void button4_Click(object sender, EventArgs e)
        {
            MakeMove("Бумага");
        }

        private void button5_Click(object sender, EventArgs e)
        {
            waitDraw = true;
            SetButtons(false);
            label7.Text = "Ожидание ответа соперника...";
            Send("DRAW|" + game);
        }

        private void button6_Click(object sender, EventArgs e)
        {
            Send("LOSE|" + game);
            EndGame("Поражение (вы сдались)");
        }
    }
}
