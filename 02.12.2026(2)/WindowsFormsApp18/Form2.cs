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
    public partial class Form2 : Form
    {
        public Form2()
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
                sistemy.Add("Brave");
            if (sistemy.Count == 0)
            {
                MessageBox.Show("Выберите хотя бы одну поисковую систему");
                return;
            }

            button1.Enabled = false;
            dataGridView1.Rows.Clear();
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
                List<Rezultat> list = await Task.Run(() => Poisk.Tekst(sistema, text));
                if (IsDisposed)
                    return "";
                foreach (Rezultat r in list)
                {
                    int n = dataGridView1.Rows.Add(sistema, r.Zagolovok, r.Adres, r.Opisanie);
                    dataGridView1.Rows[n].Tag = r.Ssylka;
                }
                return sistema + ": " + list.Count;
            }
            catch (Exception ex)
            {
                return sistema + ": ошибка (" + ex.Message + ")";
            }
        }

        void Otkryt()
        {
            if (dataGridView1.CurrentRow == null)
                return;
            string url = dataGridView1.CurrentRow.Tag as string;
            if (url == null || !url.StartsWith("http"))
                return;
            try
            {
                Process.Start(url);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Otkryt();
        }

        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                Otkryt();
        }
    }
}
