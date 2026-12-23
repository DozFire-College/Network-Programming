using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace WindowsFormsApp18
{
    public class Rezultat
    {
        public string Zagolovok;
        public string Adres;
        public string Opisanie;
        public string Ssylka;
    }

    public class Kartinka
    {
        public string Nazvanie;
        public string Preview;
        public string Ssylka;
    }

    public static class Poisk
    {
        public static List<Rezultat> Tekst(string sistema, string text)
        {
            string q = Uri.EscapeDataString(text);
            if (sistema == "Bing")
                return Bing(Zagruzit("https://www.bing.com/search?q=" + q));
            if (sistema == "Yahoo")
                return Yahoo(Zagruzit("https://search.yahoo.com/search?p=" + q));
            return Brave(Zagruzit("https://search.brave.com/search?q=" + q));
        }

        public static List<Kartinka> Kartinki(string sistema, string text)
        {
            string q = Uri.EscapeDataString(text);
            if (sistema == "Bing")
                return BingKartinki(Zagruzit("https://www.bing.com/images/search?q=" + q));
            if (sistema == "Yahoo")
                return YahooKartinki(Zagruzit("https://images.search.yahoo.com/search/images?p=" + q));
            return YandexKartinki(Zagruzit("https://yandex.ru/images/search?text=" + q));
        }

        static string Zagruzit(string url)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36";
            req.Accept = "text/html";
            req.Headers.Add("Accept-Language", "ru-RU,ru;q=0.9,en;q=0.8");
            req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            req.CookieContainer = new CookieContainer();
            req.Timeout = 15000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string html = sr.ReadToEnd();
                if (resp.ResponseUri.AbsoluteUri.Contains("captcha"))
                    throw new Exception("сайт просит ввести капчу");
                return html;
            }
        }

        static List<Rezultat> Bing(string html)
        {
            List<Rezultat> list = new List<Rezultat>();
            string[] bloki = Regex.Split(html, "<li class=\"b_algo\"");
            for (int i = 1; i < bloki.Length; i++)
            {
                Match m = Regex.Match(bloki[i], "<h2[^>]*><a[^>]*?href=\"(.*?)\"[^>]*>(.*?)</a>", RegexOptions.Singleline);
                if (!m.Success)
                    continue;
                Rezultat r = new Rezultat();
                r.Ssylka = WebUtility.HtmlDecode(m.Groups[1].Value);
                Match u = Regex.Match(r.Ssylka, "[?&]u=a1([^&]+)");
                if (u.Success)
                    r.Ssylka = IzBase64(u.Groups[1].Value);
                r.Adres = Uri.UnescapeDataString(r.Ssylka);
                r.Zagolovok = Ochistit(m.Groups[2].Value);
                r.Opisanie = Ochistit(Naiti(bloki[i], "<p[^>]*>(.*?)</p>"));
                list.Add(r);
            }
            return list;
        }

        static List<Rezultat> Yahoo(string html)
        {
            List<Rezultat> list = new List<Rezultat>();
            string[] bloki = Regex.Split(html, "<div class=\"dd[^\"]* algo ");
            for (int i = 1; i < bloki.Length; i++)
            {
                string zagolovok = Naiti(bloki[i], "<h3[^>]*>(.*?)</h3>");
                string href = WebUtility.HtmlDecode(Naiti(bloki[i], "href=\"(.*?)\""));
                if (zagolovok == "" || href == "")
                    continue;
                Rezultat r = new Rezultat();
                r.Ssylka = href;
                Match u = Regex.Match(href, "/RU=(.*?)/RK=");
                if (u.Success)
                    r.Ssylka = Uri.UnescapeDataString(u.Groups[1].Value);
                r.Adres = Uri.UnescapeDataString(r.Ssylka);
                r.Zagolovok = Ochistit(zagolovok);
                r.Opisanie = Ochistit(Naiti(bloki[i], "<div class=\"compText[^>]*>(.*?)</div>"));
                list.Add(r);
            }
            return list;
        }

        static List<Rezultat> Brave(string html)
        {
            List<Rezultat> list = new List<Rezultat>();
            string[] bloki = Regex.Split(html, " data-type=\"web\"");
            for (int i = 1; i < bloki.Length; i++)
            {
                string zagolovok = Naiti(bloki[i], "search-snippet-title[^>]*>(.*?)</div>");
                string href = WebUtility.HtmlDecode(Naiti(bloki[i], "<a href=\"(.*?)\""));
                if (zagolovok == "" || href == "")
                    continue;
                if (href.StartsWith("/"))
                    href = "https://search.brave.com" + href;
                Rezultat r = new Rezultat();
                r.Ssylka = href;
                r.Adres = Regex.Replace(Ochistit(Naiti(bloki[i], "<cite[^>]*>(.*?)</cite>")), "\\s*›\\s*", "/");
                r.Zagolovok = Ochistit(zagolovok);
                r.Opisanie = Ochistit(Naiti(bloki[i], "<div class=\"content [^>]*>(.*?)</div>"));
                list.Add(r);
            }
            return list;
        }

        static List<Kartinka> BingKartinki(string html)
        {
            List<Kartinka> list = new List<Kartinka>();
            foreach (Match m in Regex.Matches(html, "class=\"iusc\"[^>]*? m=\"(.*?)\"", RegexOptions.Singleline))
            {
                string json = WebUtility.HtmlDecode(m.Groups[1].Value);
                Dobavit(list, Pole(json, "t"), Pole(json, "turl"), Pole(json, "murl"));
            }
            return list;
        }

        static List<Kartinka> YahooKartinki(string html)
        {
            List<Kartinka> list = new List<Kartinka>();
            string[] bloki = Regex.Split(html, "data-origurl=\"");
            for (int i = 1; i < bloki.Length; i++)
            {
                string ssylka = WebUtility.HtmlDecode(bloki[i].Substring(0, Math.Max(0, bloki[i].IndexOf('"'))));
                string preview = WebUtility.HtmlDecode(Naiti(bloki[i], "<img[^>]*? src=\"(.*?)\""));
                Dobavit(list, Ochistit(Naiti(bloki[i], "tile-title[^>]*>(.*?)</p>")), preview, ssylka);
            }
            return list;
        }

        static List<Kartinka> YandexKartinki(string html)
        {
            List<Kartinka> list = new List<Kartinka>();
            string[] bloki = Regex.Split(WebUtility.HtmlDecode(html), "(?=\"image\":\"//avatars)");
            for (int i = 1; i < bloki.Length; i++)
                Dobavit(list, Pole(bloki[i], "alt"), "https:" + Pole(bloki[i], "image"), Pole(bloki[i], "origUrl"));
            return list;
        }

        static void Dobavit(List<Kartinka> list, string nazvanie, string preview, string ssylka)
        {
            if (!preview.StartsWith("http") || !ssylka.StartsWith("http"))
                return;
            Kartinka k = new Kartinka();
            k.Nazvanie = nazvanie;
            k.Preview = preview;
            k.Ssylka = ssylka;
            list.Add(k);
        }

        static string Naiti(string html, string shablon)
        {
            return Regex.Match(html, shablon, RegexOptions.Singleline).Groups[1].Value;
        }

        static string Pole(string json, string imya)
        {
            Match m = Regex.Match(json, "\"" + imya + "\":\"((?:\\\\.|[^\"\\\\])*)\"");
            return Regex.Unescape(m.Groups[1].Value);
        }

        static string IzBase64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            while (s.Length % 4 != 0)
                s += "=";
            return Encoding.UTF8.GetString(Convert.FromBase64String(s));
        }

        static string Ochistit(string html)
        {
            string s = Regex.Replace(html, "<!--.*?-->", "", RegexOptions.Singleline);
            s = Regex.Replace(s, "<[^>]+>", "");
            s = WebUtility.HtmlDecode(Kirillica(s));
            s = Regex.Replace(s, "\\s+", " ");
            return s.Trim();
        }

        static string Kirillica(string s)
        {
            if (!s.Contains("cy;"))
                return s;
            string bukvy = "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
            string[] kody = { "a", "b", "v", "g", "d", "ie", "io", "zh", "z", "i", "j", "k", "l", "m", "n", "o", "p", "r", "s", "t", "u", "f", "kh", "ts", "ch", "sh", "shch", "hard", "y", "soft", "e", "yu", "ya" };
            for (int i = 0; i < kody.Length; i++)
            {
                s = s.Replace("&" + kody[i] + "cy;", bukvy[i].ToString());
                s = s.Replace("&" + kody[i].ToUpper() + "cy;", bukvy[i].ToString().ToUpper());
            }
            return s;
        }
    }
}
