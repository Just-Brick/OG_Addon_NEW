using System;
using System.Security.Cryptography;
using System.Text;

namespace OG_Addon
{
    public class Cryptography
    {
        public static string ComputeHash_MD5(string input)
        {
            if (string.IsNullOrEmpty(input)) { return string.Empty; }
            MD5 md5 = MD5.Create();

            byte[] b = Encoding.ASCII.GetBytes(input);
            byte[] hash = md5.ComputeHash(b);

            StringBuilder sb = new StringBuilder();
            foreach (var a in hash)
            {
                sb.Append(a.ToString("X2"));
            }

            return Convert.ToString(sb);
        }
    }
}
