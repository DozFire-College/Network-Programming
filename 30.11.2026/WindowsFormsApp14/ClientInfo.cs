using System;
using System.Net;

namespace WindowsFormsApp14
{
    public class ClientInfo
    {
        public string Name;
        public IPEndPoint EndPoint;
        public DateTime LastTime;

        public override string ToString()
        {
            return Name + " (" + EndPoint + ")";
        }
    }
}
