using System;

namespace WindowsFormsApp14
{
    public class ViolationInfo
    {
        public string Name;
        public string Place;
        public string Text;
        public DateTime Time;

        public override string ToString()
        {
            return "[" + Time.ToLongTimeString() + "] " + Name + " (" + Place + "): " + Text;
        }
    }
}
