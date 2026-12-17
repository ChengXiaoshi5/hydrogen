using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;

namespace HydrogenAPI.Models
{
    public static class AuthOptions
    {
        public const string ISSUER = "HydrogenAPI";
        public const string AUDIENCE = "HydrogenClient";
        public const int LIFETIME = 60; // минуты

        // Учебный сервер создаёт новый ключ при каждом запуске.
        private static readonly SymmetricSecurityKey Key =
            new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        public static SymmetricSecurityKey GetSymmetricSecurityKey()
        {
            return Key;
        }
    }
}
