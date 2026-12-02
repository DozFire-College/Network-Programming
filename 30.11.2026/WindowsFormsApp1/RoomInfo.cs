namespace WindowsFormsApp1
{
    public class RoomInfo
    {
        public string Name;
        public int Count;
        public int Max;

        public override string ToString()
        {
            return Name + " (" + Count + "/" + Max + ")";
        }
    }
}
