using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp18
{
    public partial class Form3 : Form
    {
        public Form3()
        {
            InitializeComponent();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string text = textBox1.Text.Trim();
            if (text == "")
            {
                MessageBox.Show("Введите текст для поиска");
                return;
            }

            List<string> sistemy = new List<string>();
            if (checkBox1.Checked)
                sistemy.Add("Bing");
            if (checkBox2.Checked)
                sistemy.Add("Yahoo");
            if (checkBox3.Checked)
                sistemy.Add("Яндекс");
            if (sistemy.Count == 0)
            {
                MessageBox.Show("Выберите хотя бы одну поисковую систему");
                return;
            }

            button1.Enabled = false;
            Ubrat();
            label2_status.Text = "Поиск...";

            string[] itogi = await Task.WhenAll(sistemy.Select(x => Iskat(x, text)));
            if (IsDisposed)
                return;

            label2_status.Text = string.Join("     ", itogi);
            button1.Enabled = true;
        }

        async Task<string> Iskat(string sistema, string text)
        {
            try
            {
                List<Kartinka> list = await Task.Run(() => Poisk.Kartinki(sistema, text));
                if (IsDisposed)
                    return "";
                Pokazat(sistema, list);
                return sistema + ": " + list.Count;
            }
            catch (Exception ex)
            {
                return sistema + ": ошибка (" + ex.Message + ")";
            }
        }

        void Pokazat(string sistema, List<Kartinka> list)
        {
            if (list.Count == 0)
                return;

            flowLayoutPanel1.SuspendLayout();
            Label lb = new Label();
            lb.AutoSize = true;
            lb.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Bold);
            lb.Margin = new Padding(3, 10, 3, 5);
            lb.Text = sistema;
            flowLayoutPanel1.Controls.Add(lb);
            flowLayoutPanel1.SetFlowBreak(lb, true);

            PictureBox pb = null;
            foreach (Kartinka k in list)
            {
                pb = new PictureBox();
                pb.Size = new Size(170, 130);
                pb.SizeMode = PictureBoxSizeMode.Zoom;
                pb.BorderStyle = BorderStyle.FixedSingle;
                pb.Cursor = Cursors.Hand;
                pb.Tag = k.Ssylka;
                pb.Click += PictureBox_Click;
                toolTip1.SetToolTip(pb, k.Nazvanie);
                flowLayoutPanel1.Controls.Add(pb);
                pb.LoadAsync(k.Preview);
            }
            flowLayoutPanel1.SetFlowBreak(pb, true);
            flowLayoutPanel1.ResumeLayout();
        }

        void Ubrat()
        {
            toolTip1.RemoveAll();
            while (flowLayoutPanel1.Controls.Count > 0)
            {
                Control c = flowLayoutPanel1.Controls[0];
                PictureBox pb = c as PictureBox;
                if (pb != null)
                    pb.CancelAsync();
                flowLayoutPanel1.Controls.Remove(c);
                c.Dispose();
            }
        }

        private void PictureBox_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start((string)((PictureBox)sender).Tag);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }
}
