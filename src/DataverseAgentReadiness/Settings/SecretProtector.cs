using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DataverseAgentReadiness.Settings
{
    /// <summary>
    /// Encrypts a secret with Windows DPAPI for the current Windows user.
    /// Source: https://learn.microsoft.com/dotnet/standard/security/how-to-use-data-protection
    /// </summary>
    public static class SecretProtector
    {
        private const int EntropyLength = 16;

        /// <summary>Returns the encrypted secret as Base64 text: random entropy, then the encrypted bytes.</summary>
        public static string Protect(string secret)
        {
            var entropy = new byte[EntropyLength];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(entropy);
            var encrypted = ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(entropy.Concat(encrypted).ToArray());
        }

        /// <summary>Returns the secret, or null when there is none, when another Windows user encrypted it or when it is damaged.</summary>
        public static string Unprotect(string protectedSecret)
        {
            if (string.IsNullOrEmpty(protectedSecret)) return null;

            try
            {
                var bytes = Convert.FromBase64String(protectedSecret);
                var secret = ProtectedData.Unprotect(bytes.Skip(EntropyLength).ToArray(), bytes.Take(EntropyLength).ToArray(), DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(secret);
            }
            catch (Exception ex) when (ex is CryptographicException || ex is FormatException)
            {
                return null;
            }
        }
    }
}
