using System.Collections.Generic;
using System.Linq;

namespace WindowsFormsApp14
{
    public static class Rates
    {
        static Dictionary<string, double> list = new Dictionary<string, double>
        {
            { "USD", 1 },
            { "EURO", 0.86 },
            { "GBP", 0.75 },
            { "RUB", 78.5 },
            { "UAH", 42.2 },
            { "KZT", 515 },
            { "CNY", 7.08 },
            { "JPY", 155.3 }
        };

        public static string[] Names
        {
            get { return list.Keys.ToArray(); }
        }

        public static bool TryGet(string from, string to, out double rate)
        {
            rate = 0;
            if (from == "EUR")
                from = "EURO";
            if (to == "EUR")
                to = "EURO";
            if (!list.ContainsKey(from) || !list.ContainsKey(to))
                return false;
            rate = list[to] / list[from];
            return true;
        }
    }
}
