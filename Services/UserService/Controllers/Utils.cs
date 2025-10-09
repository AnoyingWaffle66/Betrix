using System.Security.Cryptography;
using System.Text;

namespace UserService;

public class Utils
{
    public static string GetHashedString(string inputString)
    {
        return GetHashedString(Encoding.UTF8.GetBytes(inputString));
    }

    public static string GetHashedString(byte[] inputBytes)
    {
        byte[] salt = Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("PASSWORD_SALT")!);

        byte[] saltedInputBytes = new byte[inputBytes.Length + salt.Length];

        inputBytes.CopyTo(saltedInputBytes, 0);
        salt.CopyTo(saltedInputBytes, inputBytes.Length);

        using (SHA512 shaM = SHA512.Create())
        {
            byte[] hash = shaM.ComputeHash(saltedInputBytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }
    }
}