using System;
using System.Text;
using UnityEngine;

namespace Studio.Runtime.Save
{
    public sealed class SaveReadResult
    {
        private SaveReadResult(SaveFile file, string error, bool wasEncrypted)
        {
            File = file;
            Error = error;
            WasEncrypted = wasEncrypted;
        }

        public bool Ok => File != null;

        public SaveFile File { get; }

        public string Error { get; }

        public bool WasEncrypted { get; }

        public static SaveReadResult Success(SaveFile file, bool wasEncrypted) => new SaveReadResult(file, null, wasEncrypted);

        public static SaveReadResult Failure(string error, bool wasEncrypted = false) => new SaveReadResult(null, error, wasEncrypted);
    }

    /// <summary>Turns a <see cref="SaveFile"/> into bytes and back: JSON, optionally encrypted.</summary>
    public static class SaveSerializer
    {
        private static readonly UTF8Encoding s_utf8 = new UTF8Encoding(false);

        public static byte[] Serialize(SaveFile file, bool prettyPrint, string passphrase)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            file.Format = SaveFile.CurrentFormat;
            var bytes = s_utf8.GetBytes(JsonUtility.ToJson(file, prettyPrint));
            return string.IsNullOrEmpty(passphrase) ? bytes : SaveCipher.Encrypt(bytes, passphrase);
        }

        public static SaveReadResult Deserialize(byte[] data, string passphrase)
        {
            if (data == null || data.Length == 0)
            {
                return SaveReadResult.Failure("The save file is empty.");
            }

            var encrypted = SaveCipher.IsEncrypted(data);
            var plain = data;
            if (encrypted && !SaveCipher.TryDecrypt(data, passphrase, out plain, out var cipherError))
            {
                return SaveReadResult.Failure(cipherError, true);
            }

            var json = s_utf8.GetString(plain).TrimStart('\uFEFF');
            SaveFile file;
            try
            {
                file = JsonUtility.FromJson<SaveFile>(json);
            }
            catch (ArgumentException)
            {
                return SaveReadResult.Failure("The save file is not valid JSON.", encrypted);
            }

            if (file == null || file.Format <= 0)
            {
                return SaveReadResult.Failure("The file is not a Studio save.", encrypted);
            }

            if (file.Format > SaveFile.CurrentFormat)
            {
                return SaveReadResult.Failure("The file was written by a newer version of the Save System.", encrypted);
            }

            file.Normalize();
            return SaveReadResult.Success(file, encrypted);
        }
    }
}
