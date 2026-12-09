using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace WindowsFormsApp17
{
    public partial class Form2 : Form
    {
        CultureInfo ru = new CultureInfo("ru-RU");
        Dictionary<string, Image> ikonki = new Dictionary<string, Image>();

        public Form2()
        {
            InitializeComponent();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            label3.Text = "";
            label4.Text = "";
            label5.Text = "";
            label6.Text = "";
            label7.Text = "";
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            string key = textBox1.Text.Trim();
            string gorod = textBox2.Text.Trim();
            if (key == "")
            {
                MessageBox.Show("Введите API ключ openweathermap.org");
                return;
            }
            if (gorod == "")
            {
                MessageBox.Show("Введите название города");
                return;
            }

            button1.Enabled = false;
            label7.Text = "Загрузка...";
            try
            {
                string url = "https://api.openweathermap.org/data/2.5/weather?q=" + Uri.EscapeDataString(gorod) + "&appid=" + Uri.EscapeDataString(key) + "&units=metric&lang=ru";
                string otvet = await Task.Run(() => Zapros(url));
                if (IsDisposed)
                    return;
                Dictionary<string, object> d = Json(otvet);
                await Seichas(d);
                if (IsDisposed)
                    return;

                Dictionary<string, object> coord = Obj(d, "coord");
                string lat = Chislo(coord["lat"]).ToString(CultureInfo.InvariantCulture);
                string lon = Chislo(coord["lon"]).ToString(CultureInfo.InvariantCulture);
                await Prognoz(key, lat, lon);
            }
            catch (Exception ex)
            {
                if (IsDisposed)
                    return;
                label7.Text = "Ошибка: " + ex.Message;
                MessageBox.Show("Не удалось получить погоду\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            if (!IsDisposed)
                button1.Enabled = true;
        }

        async Task Seichas(Dictionary<string, object> d)
        {
            Dictionary<string, object> main = Obj(d, "main");
            Dictionary<string, object> w = (Dictionary<string, object>)Spisok(d["weather"])[0];
            Dictionary<string, object> wind = Obj(d, "wind");
            Dictionary<string, object> sys = Obj(d, "sys");
            int sdvig = (int)Chislo(d["timezone"]);

            string imya = d["name"].ToString();
            if (sys.ContainsKey("country"))
                imya += ", " + sys["country"];
            label3.Text = imya;
            label4.Text = Temp(Chislo(main["temp"]));
            label5.Text = Bolshaya(w["description"].ToString());

            string veter = Chislo(wind["speed"]).ToString("0.#") + " м/с";
            if (wind.ContainsKey("deg"))
                veter += ", " + Napravlenie(Chislo(wind["deg"]));

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Ощущается как: " + Temp(Chislo(main["feels_like"])));
            sb.AppendLine("Мин / макс: " + Temp(Chislo(main["temp_min"])) + " / " + Temp(Chislo(main["temp_max"])));
            sb.AppendLine("Влажность: " + main["humidity"] + " %");
            sb.AppendLine("Давление: " + Math.Round(Chislo(main["pressure"]) * 0.750062) + " мм рт. ст.");
            sb.AppendLine("Ветер: " + veter);
            if (d.ContainsKey("clouds"))
                sb.AppendLine("Облачность: " + Obj(d, "clouds")["all"] + " %");
            if (d.ContainsKey("visibility"))
                sb.AppendLine("Видимость: " + (Chislo(d["visibility"]) / 1000).ToString("0.#") + " км");
            sb.Append("Восход: " + Vremya(sys["sunrise"], sdvig).ToString("HH:mm") + "    Закат: " + Vremya(sys["sunset"], sdvig).ToString("HH:mm"));
            label6.Text = sb.ToString();

            groupBox1.Text = "Погода сейчас (местное время " + Vremya(d["dt"], sdvig).ToString("dd.MM.yyyy HH:mm") + ")";
            pictureBox1.Image = await Ikonka(w["icon"].ToString(), true);
        }

        async Task Prognoz(string key, string lat, string lon)
        {
            dataGridView1.Rows.Clear();
            label7.Text = "Загрузка прогноза...";
            bool est = false;
            Dictionary<string, object> d = null;
            try
            {
                string url = "https://api.openweathermap.org/data/3.0/onecall?lat=" + lat + "&lon=" + lon + "&exclude=current,minutely,hourly,alerts&appid=" + Uri.EscapeDataString(key) + "&units=metric&lang=ru";
                string otvet = await Task.Run(() => Zapros(url));
                d = Json(otvet);
                est = d.ContainsKey("daily");
            }
            catch
            {
                est = false;
            }
            if (IsDisposed)
                return;

            if (!est)
            {
                await Prognoz5(key, lat, lon);
                return;
            }

            int sdvig = (int)Chislo(d["timezone_offset"]);
            IList dni = Spisok(d["daily"]);
            for (int i = 1; i < dni.Count && i <= 7; i++)
            {
                Dictionary<string, object> den = (Dictionary<string, object>)dni[i];
                Dictionary<string, object> t = Obj(den, "temp");
                Dictionary<string, object> w = (Dictionary<string, object>)Spisok(den["weather"])[0];
                double osadki = den.ContainsKey("pop") ? Chislo(den["pop"]) * 100 : 0;
                await DobavitDen(Vremya(den["dt"], sdvig), w["icon"].ToString(), Chislo(t["max"]), Chislo(t["min"]), w["description"].ToString(), Chislo(den["wind_speed"]), Chislo(den["humidity"]), osadki);
                if (IsDisposed)
                    return;
            }
            groupBox2.Text = "Прогноз на 7 дней";
            label7.Text = "Готово. Обновлено в " + DateTime.Now.ToString("HH:mm:ss");
        }

        async Task Prognoz5(string key, string lat, string lon)
        {
            dataGridView1.Rows.Clear();
            string url = "https://api.openweathermap.org/data/2.5/forecast?lat=" + lat + "&lon=" + lon + "&appid=" + Uri.EscapeDataString(key) + "&units=metric&lang=ru";
            string otvet = await Task.Run(() => Zapros(url));
            if (IsDisposed)
                return;
            Dictionary<string, object> d = Json(otvet);
            int sdvig = (int)Chislo(Obj(d, "city")["timezone"]);
            DateTime segodnya = DateTime.UtcNow.AddSeconds(sdvig).Date;

            var dni = Spisok(d["list"]).Cast<Dictionary<string, object>>()
                .GroupBy(x => Vremya(x["dt"], sdvig).Date)
                .Where(g => g.Key > segodnya)
                .Take(7)
                .ToList();

            foreach (var g in dni)
            {
                List<Dictionary<string, object>> chasy = g.ToList();
                double max = chasy.Max(x => Chislo(Obj(x, "main")["temp_max"]));
                double min = chasy.Min(x => Chislo(Obj(x, "main")["temp_min"]));
                double veter = chasy.Average(x => Chislo(Obj(x, "wind")["speed"]));
                double vlaga = chasy.Average(x => Chislo(Obj(x, "main")["humidity"]));
                double osadki = chasy.Max(x => x.ContainsKey("pop") ? Chislo(x["pop"]) : 0) * 100;
                Dictionary<string, object> polden = chasy.OrderBy(x => Math.Abs(Vremya(x["dt"], sdvig).Hour - 13)).First();
                Dictionary<string, object> w = (Dictionary<string, object>)Spisok(polden["weather"])[0];
                await DobavitDen(g.Key, w["icon"].ToString(), max, min, w["description"].ToString(), veter, vlaga, osadki);
                if (IsDisposed)
                    return;
            }
            groupBox2.Text = "Прогноз на " + dataGridView1.Rows.Count + " дн.";
            label7.Text = "Ключ без подписки One Call 3.0, поэтому прогноз взят из бесплатного API 2.5 (до 5 дней)";
        }

        async Task DobavitDen(DateTime data, string icon, double max, double min, string opisanie, double veter, double vlaga, double osadki)
        {
            Image img = await Ikonka(icon, false);
            if (IsDisposed)
                return;
            dataGridView1.Rows.Add(img,
                data.ToString("dd.MM, ", ru) + data.ToString("dddd", ru),
                Temp(max) + " / " + Temp(min),
                Bolshaya(opisanie),
                veter.ToString("0.#") + " м/с",
                Math.Round(vlaga) + " %",
                Math.Round(osadki) + " %");
        }

        async Task<Image> Ikonka(string kod, bool big)
        {
            string imya = big ? kod + "@2x" : kod;
            if (ikonki.ContainsKey(imya))
                return ikonki[imya];
            try
            {
                byte[] bytes = await Task.Run(() =>
                {
                    using (WebClient wc = new WebClient())
                        return wc.DownloadData("https://openweathermap.org/img/wn/" + imya + ".png");
                });
                Image img = Image.FromStream(new MemoryStream(bytes));
                ikonki[imya] = img;
                return img;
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

                string soobshenie = text;
                try
                {
                    Dictionary<string, object> d = Json(text);
                    if (d.ContainsKey("message"))
                        soobshenie = d["message"].ToString();
                }
                catch
                {
                }
                if (soobshenie == "city not found")
                    soobshenie = "Город не найден";
                else if (soobshenie.StartsWith("Invalid API key"))
                    soobshenie = "Неверный API ключ (новый ключ начинает работать примерно через час после регистрации)";
                throw new Exception(soobshenie);
            }
        }

        Dictionary<string, object> Json(string text)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            return js.Deserialize<Dictionary<string, object>>(text);
        }

        Dictionary<string, object> Obj(Dictionary<string, object> d, string name)
        {
            return (Dictionary<string, object>)d[name];
        }

        IList Spisok(object o)
        {
            return (IList)o;
        }

        double Chislo(object o)
        {
            return Convert.ToDouble(o, CultureInfo.InvariantCulture);
        }

        DateTime Vremya(object unix, int sdvig)
        {
            return new DateTime(1970, 1, 1).AddSeconds(Chislo(unix) + sdvig);
        }

        string Temp(double t)
        {
            return Math.Round(t).ToString("+0;-0;0") + " °C";
        }

        string Bolshaya(string s)
        {
            if (s == "")
                return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        string Napravlenie(double deg)
        {
            string[] storony = { "С", "СВ", "В", "ЮВ", "Ю", "ЮЗ", "З", "СЗ" };
            return storony[(int)Math.Round(deg / 45) % 8];
        }
    }
}
