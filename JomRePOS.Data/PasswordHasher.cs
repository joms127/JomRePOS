using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;


namespace JomRePOS.Data
{
    public static class PasswordHasher
    {
        public static string Hash(string salt, string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }


        public static string NewSalt()
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-", "");
           
        }

        public static bool Verify(string salt, string password, string expectedHash)
        {
            return string.Equals(Hash(salt, password), expectedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}