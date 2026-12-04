using System;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace WindowsFormsApp15
{
    public static class Helper
    {
        public static void Send(Socket soc, string text)
        {
            soc.Send(Encoding.UTF8.GetBytes(text));
        }

        public static string Receive(Socket soc)
        {
            MemoryStream ms = new MemoryStream();
            byte[] buff = new byte[1024];
            int len;
            while ((len = soc.Receive(buff)) > 0)
                ms.Write(buff, 0, len);
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }
}
