using System.Security.Cryptography;
using System.Text;

namespace MarufMallForShop.Helpers
{
    public class FunctionsHelper
    {
        public string GetSHA1String(string input)
        {
            var sign = "";
            using (var md5Hash = SHA1.Create())
            {
                sign = GetSHA1Hash(md5Hash, input);
            }

            return sign;
        }
        public string GetSHA1Hash(SHA1 sha1Hash, string input)
        {
            var data = sha1Hash.ComputeHash(Encoding.UTF8.GetBytes(input));

            var sBuilder = new StringBuilder();
            for (var i = 0; i < data.Length; i++) sBuilder.Append(data[i].ToString("x2"));
            return sBuilder.ToString();
        }
        public string ComputeMd5Hash()
        {
            string hashText = "Maruf" + DateTime.Now.ToString("yyyyddMMHH-mmssfff") + "Mall";
            // Use input string to calculate MD5 hash
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(hashText);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                // Convert the byte array to a hexadecimal string
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("x2"));
                }

                return sb.ToString();
            }
        }
    }
}
