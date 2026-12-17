using System.Text;
using NUnit.Framework;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveCipherTests
    {
        private static readonly byte[] s_plain = Encoding.UTF8.GetBytes("{\"hello\":\"world\"}");

        [Test]
        public void EncryptThenDecrypt_ReturnsTheOriginalBytes()
        {
            var encrypted = SaveCipher.Encrypt(s_plain, "correct horse");

            Assert.IsTrue(SaveCipher.IsEncrypted(encrypted));
            Assert.IsTrue(SaveCipher.TryDecrypt(encrypted, "correct horse", out var plain, out var error), error);
            CollectionAssert.AreEqual(s_plain, plain);
        }

        [Test]
        public void Encrypt_UsesANewSaltEachTime()
        {
            var first = SaveCipher.Encrypt(s_plain, "pass");
            var second = SaveCipher.Encrypt(s_plain, "pass");

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void TryDecrypt_FailsWithTheWrongPassphrase()
        {
            var encrypted = SaveCipher.Encrypt(s_plain, "right");

            Assert.IsFalse(SaveCipher.TryDecrypt(encrypted, "wrong", out _, out var error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryDecrypt_FailsWhenTheFileWasAltered()
        {
            var encrypted = SaveCipher.Encrypt(s_plain, "pass");
            encrypted[encrypted.Length - 1] ^= 0xFF;

            Assert.IsFalse(SaveCipher.TryDecrypt(encrypted, "pass", out _, out _));
        }

        [Test]
        public void TryDecrypt_FailsWithoutAPassphrase()
        {
            var encrypted = SaveCipher.Encrypt(s_plain, "pass");

            Assert.IsFalse(SaveCipher.TryDecrypt(encrypted, null, out _, out var error));
            StringAssert.Contains("passphrase", error);
        }

        [Test]
        public void IsEncrypted_IsFalseForPlainJson()
        {
            Assert.IsFalse(SaveCipher.IsEncrypted(s_plain));
            Assert.IsFalse(SaveCipher.IsEncrypted(null));
        }
    }
}
