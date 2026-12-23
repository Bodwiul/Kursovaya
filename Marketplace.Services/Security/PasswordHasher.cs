using System.Text.RegularExpressions;

namespace Marketplace.Services.Security;

/// <summary>Хеширование паролей алгоритмом bcrypt (NFR-27) и проверка требований к паролю (BR-4).</summary>
public static class PasswordHasher
{
    private const int WorkFactor = 10;

    private static readonly Regex Policy =
        new(@"^(?=.*[a-zа-я])(?=.*[A-ZА-Я])(?=.*\d).{8,}$", RegexOptions.Compiled);

    public static string Hash(string password) =>
        global::BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public static bool Verify(string password, string hash)
    {
        try
        {
            return global::BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Не менее 8 символов, заглавные и строчные буквы, цифры.</summary>
    public static bool MeetsPolicy(string password) => !string.IsNullOrEmpty(password) && Policy.IsMatch(password);
}
