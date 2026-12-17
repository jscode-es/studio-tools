using System;
using System.Security.Cryptography;

namespace Studio.Runtime.Save
{
    /// <summary>
    /// Optional encryption of save files: AES-256-CBC with an HMAC-SHA256 over the whole file, keys derived from a
    /// passphrase with PBKDF2 and a random salt per save. It stops casual editing of a save and detects damaged or
    /// altered files. It is not protection against a determined player: the passphrase ships inside the game.
    /// </summary>
    public static class SaveCipher
    {
        private const byte FormatVersion = 1;
        private const int SaltSize = 16;
        private const int IvSize = 16;
        private const int MacSize = 32;
        private const int KeySize = 32;
        private const int Iterations = 10000;
        private static readonly byte[] s_magic = { (byte)'S', (byte)'T', (byte)'S', (byte)'V' };

        private static int HeaderSize => s_magic.Length + 1 + SaltSize + IvSize;

        /// <summary>True when the data starts with the marker of an encrypted save.</summary>
        public static bool IsEncrypted(byte[] data)
        {
            if (data == null || data.Length < s_magic.Length)
            {
                return false;
            }

            for (var i = 0; i < s_magic.Length; i++)
            {
                if (data[i] != s_magic[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static byte[] Encrypt(byte[] plain, string passphrase)
        {
            if (plain == null)
            {
                throw new ArgumentNullException(nameof(plain));
            }

            if (string.IsNullOrEmpty(passphrase))
            {
                throw new ArgumentException("A passphrase is required to encrypt.", nameof(passphrase));
            }

            var salt = RandomBytes(SaltSize);
            var iv = RandomBytes(IvSize);
            DeriveKeys(passphrase, salt, out var encryptionKey, out var macKey);

            byte[] cipherText;
            using (var aes = Aes.Create())
            {
                aes.Key = encryptionKey;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using (var encryptor = aes.CreateEncryptor())
                {
                    cipherText = encryptor.TransformFinalBlock(plain, 0, plain.Length);
                }
            }

            var result = new byte[HeaderSize + cipherText.Length + MacSize];
            var offset = 0;
            Buffer.BlockCopy(s_magic, 0, result, offset, s_magic.Length);
            offset += s_magic.Length;
            result[offset++] = FormatVersion;
            Buffer.BlockCopy(salt, 0, result, offset, SaltSize);
            offset += SaltSize;
            Buffer.BlockCopy(iv, 0, result, offset, IvSize);
            offset += IvSize;
            Buffer.BlockCopy(cipherText, 0, result, offset, cipherText.Length);
            offset += cipherText.Length;

            using (var hmac = new HMACSHA256(macKey))
            {
                var mac = hmac.ComputeHash(result, 0, offset);
                Buffer.BlockCopy(mac, 0, result, offset, MacSize);
            }

            return result;
        }

        public static bool TryDecrypt(byte[] data, string passphrase, out byte[] plain, out string error)
        {
            plain = null;
            if (string.IsNullOrEmpty(passphrase))
            {
                error = "The save is encrypted and no passphrase is configured.";
                return false;
            }

            if (!IsEncrypted(data) || data.Length < HeaderSize + MacSize + 16)
            {
                error = "The file is not a valid encrypted save.";
                return false;
            }

            if (data[s_magic.Length] != FormatVersion)
            {
                error = "The encrypted save was written by a newer version of the Save System.";
                return false;
            }

            var salt = new byte[SaltSize];
            var iv = new byte[IvSize];
            Buffer.BlockCopy(data, s_magic.Length + 1, salt, 0, SaltSize);
            Buffer.BlockCopy(data, s_magic.Length + 1 + SaltSize, iv, 0, IvSize);
            DeriveKeys(passphrase, salt, out var encryptionKey, out var macKey);

            var macOffset = data.Length - MacSize;
            byte[] expected;
            using (var hmac = new HMACSHA256(macKey))
            {
                expected = hmac.ComputeHash(data, 0, macOffset);
            }

            var difference = 0;
            for (var i = 0; i < MacSize; i++)
            {
                difference |= expected[i] ^ data[macOffset + i];
            }

            if (difference != 0)
            {
                error = "The save could not be verified: the passphrase is wrong or the file is damaged.";
                return false;
            }

            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = encryptionKey;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    using (var decryptor = aes.CreateDecryptor())
                    {
                        plain = decryptor.TransformFinalBlock(data, HeaderSize, macOffset - HeaderSize);
                    }
                }
            }
            catch (CryptographicException)
            {
                error = "The save could not be decrypted: the file is damaged.";
                return false;
            }

            error = null;
            return true;
        }

        private static void DeriveKeys(string passphrase, byte[] salt, out byte[] encryptionKey, out byte[] macKey)
        {
            using (var derive = new Rfc2898DeriveBytes(passphrase, salt, Iterations, HashAlgorithmName.SHA256))
            {
                var material = derive.GetBytes(KeySize * 2);
                encryptionKey = new byte[KeySize];
                macKey = new byte[KeySize];
                Buffer.BlockCopy(material, 0, encryptionKey, 0, KeySize);
                Buffer.BlockCopy(material, KeySize, macKey, 0, KeySize);
            }
        }

        private static byte[] RandomBytes(int length)
        {
            var bytes = new byte[length];
            using (var generator = RandomNumberGenerator.Create())
            {
                generator.GetBytes(bytes);
            }

            return bytes;
        }
    }
}
