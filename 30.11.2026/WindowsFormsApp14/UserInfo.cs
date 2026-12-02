using System;

namespace WindowsFormsApp14
{
    public class UserInfo
    {
        public string Name;
        public bool Online;
        public DateTime BanTime;

        public override string ToString()
        {
            string text = Name + (Online ? " - в сети" : " - не в сети");
            if (BanTime > DateTime.Now)
                text += ", бан до " + BanTime.ToString("dd.MM HH:mm:ss");
            return text;
        }
    }
}
