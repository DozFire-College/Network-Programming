using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WindowsFormsApp17
{
    public partial class Form3 : Form
    {
        List<string> spisokId = new List<string>();
        string kluch = "";
        string nazvanie = "";
        string rezultat = "";
        int nomer;

        public Form3()
        {
            InitializeComponent();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        private void Form3_Load(object sender, EventArgs e)
        {
            label3.Text = "";
            button2.Enabled = false;
            button3.Enabled = false;
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string key = textBox1.Text.Trim();
            string film = textBox2.Text.Trim();
            if (key == "")
            {
                MessageBox.Show("Введите API ключ omdbapi.com");
                return;
            }
            if (film == "")
            {
                MessageBox.Show("Введите название фильма");
                return;
            }

            kluch = key;
            nomer++;
            listBox1.Items.Clear();
            spisokId.Clear();
            textBox3.Clear();
            pictureBox1.Image = null;
            button1.Enabled = false;
            button2.Enabled = false;
            button3.Enabled = false;
            label3.Text = "Поиск...";
            try
            {
                string url = "https://www.omdbapi.com/?apikey=" + Uri.EscapeDataString(key) + "&s=" + Uri.EscapeDataString(film);
                string otvet = await Task.Run(() => Zapros(url));
                if (IsDisposed)
                    return;
                Dictionary<string, object> d = Json(otvet);
                if (Pole(d, "Response") == "False")
                    throw new Exception(Oshibka(Pole(d, "Error")));

                foreach (Dictionary<string, object> f in (IList)d["Search"])
                {
                    listBox1.Items.Add(Pole(f, "Title") + " (" + Pole(f, "Year") + ", " + Tip(Pole(f, "Type")) + ")");
                    spisokId.Add(Pole(f, "imdbID"));
                }
                label3.Text = "Найдено: " + Pole(d, "totalResults") + ", показано: " + listBox1.Items.Count;
                button1.Enabled = true;
                if (listBox1.Items.Count > 0)
                    listBox1.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                if (IsDisposed)
                    return;
                label3.Text = "Ошибка: " + ex.Message;
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (!IsDisposed)
                button1.Enabled = true;
        }

        private async void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBox1.SelectedIndex < 0)
                return;
            string id = spisokId[listBox1.SelectedIndex];
            int n = ++nomer;
            button2.Enabled = false;
            button3.Enabled = false;
            textBox3.Clear();
            pictureBox1.Image = null;
            label3.Text = "Загрузка информации...";
            try
            {
                string url = "https://www.omdbapi.com/?apikey=" + Uri.EscapeDataString(kluch) + "&i=" + id + "&plot=full";
                string otvet = await Task.Run(() => Zapros(url));
                if (IsDisposed || n != nomer)
                    return;
                Dictionary<string, object> d = Json(otvet);
                if (Pole(d, "Response") == "False")
                    throw new Exception(Oshibka(Pole(d, "Error")));

                PokazatFilm(d);
                label3.Text = "Готово";
                button2.Enabled = true;
                button3.Enabled = true;

                string poster = Pole(d, "Poster");
                Image img = await Task.Run(() => Kartinka(poster));
                if (IsDisposed || n != nomer)
                    return;
                pictureBox1.Image = img;
            }
            catch (Exception ex)
            {
                if (IsDisposed || n != nomer)
                    return;
                label3.Text = "Ошибка: " + ex.Message;
            }
        }

        void PokazatFilm(Dictionary<string, object> d)
        {
            nazvanie = Pole(d, "Title");
            StringBuilder sb = new StringBuilder();
            Stroka(sb, "Название", Pole(d, "Title"));
            Stroka(sb, "Год", Pole(d, "Year"));
            Stroka(sb, "Тип", Tip(Pole(d, "Type")));
            Stroka(sb, "Возрастной рейтинг", Pole(d, "Rated"));
            Stroka(sb, "Дата выхода", Pole(d, "Released"));
            Stroka(sb, "Длительность", Pole(d, "Runtime"));
            Stroka(sb, "Жанр", Pole(d, "Genre"));
            Stroka(sb, "Режиссёр", Pole(d, "Director"));
            Stroka(sb, "Сценарий", Pole(d, "Writer"));
            Stroka(sb, "В ролях", Pole(d, "Actors"));
            Stroka(sb, "Страна", Pole(d, "Country"));
            Stroka(sb, "Язык", Pole(d, "Language"));
            Stroka(sb, "Сезонов", Pole(d, "totalSeasons"));
            Stroka(sb, "Награды", Pole(d, "Awards"));
            Stroka(sb, "Сборы", Pole(d, "BoxOffice"));
            Stroka(sb, "Рейтинг IMDb", Pole(d, "imdbRating") + " (" + Pole(d, "imdbVotes") + " голосов)");
            Stroka(sb, "Metascore", Pole(d, "Metascore"));

            if (d.ContainsKey("Ratings") && d["Ratings"] != null)
            {
                IList ratings = (IList)d["Ratings"];
                if (ratings.Count > 0)
                {
                    sb.AppendLine("Оценки:");
                    foreach (Dictionary<string, object> r in ratings)
                        sb.AppendLine("    " + Pole(r, "Source") + ": " + Pole(r, "Value"));
                }
            }
            Stroka(sb, "Ссылка", "https://www.imdb.com/title/" + Pole(d, "imdbID") + "/");

            string plot = Pole(d, "Plot");
            if (plot != "N/A")
            {
                sb.AppendLine();
                sb.AppendLine("Сюжет:");
                sb.AppendLine(plot);
            }

            rezultat = sb.ToString();
            textBox3.Text = rezultat;
        }

        void Stroka(StringBuilder sb, string name, string value)
        {
            if (value == "N/A" || value == "" || value.StartsWith("N/A"))
                return;
            sb.AppendLine(name + ": " + value);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Form4 f = new Form4(nazvanie, rezultat);
            f.ShowDialog(this);
        }

        private void button3_Click(object sender, EventArgs e)
        {
            saveFileDialog1.FileName = ImyaFaila(nazvanie);
            if (saveFileDialog1.ShowDialog() != DialogResult.OK)
                return;
            try
            {
                File.WriteAllText(saveFileDialog1.FileName, rezultat, Encoding.UTF8);
                label3.Text = "Сохранено: " + saveFileDialog1.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл\n" + ex.Message);
            }
        }

        public static string ImyaFaila(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');
            s = s.Trim();
            if (s == "")
                s = "film";
            return s + ".txt";
        }

        Image Kartinka(string url)
        {
            if (url == "" || url == "N/A")
                return null;
            try
            {
                using (WebClient wc = new WebClient())
                {
                    byte[] bytes = wc.DownloadData(url);
                    return Image.FromStream(new MemoryStream(bytes));
                }
            }
            catch
            {
                return null;
            }
        }

        string Zapros(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "WindowsFormsApp17";
            req.Timeout = 15000;
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    return sr.ReadToEnd();
            }
            catch (WebException ex)
            {
                if (ex.Response == null)
                    throw;
                string text;
                using (StreamReader sr = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                    text = sr.ReadToEnd();
                try
                {
                    Dictionary<string, object> d = Json(text);
                    if (d.ContainsKey("Error"))
                        text = d["Error"].ToString();
                }
                catch
                {
                }
                throw new Exception(Oshibka(text));
            }
        }

        string Oshibka(string s)
        {
            if (s == "Movie not found!")
                return "Фильм не найден";
            if (s == "Too many results.")
                return "Слишком много результатов, уточните название";
            if (s == "Invalid API key!")
                return "Неверный API ключ";
            if (s == "Request limit reached!")
                return "Исчерпан дневной лимит запросов для ключа";
            return s;
        }

        string Tip(string s)
        {
            if (s == "movie")
                return "фильм";
            if (s == "series")
                return "сериал";
            if (s == "episode")
                return "эпизод";
            if (s == "game")
                return "игра";
            return s;
        }

        Dictionary<string, object> Json(string text)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            return js.Deserialize<Dictionary<string, object>>(text);
        }

        string Pole(Dictionary<string, object> d, string name)
        {
            if (!d.ContainsKey(name) || d[name] == null)
                return "N/A";
            return d[name].ToString();
        }
    }
}
