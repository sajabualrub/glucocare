using System;
using System.Security.Cryptography;
using System.Text;

namespace GlucoCare.App.Persistence
{
    /// <summary>Thrown when stored bytes are not a valid, authentic GlucoCare envelope.</summary>
    public sealed class CorruptDataException : Exception
    {
        public CorruptDataException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Encrypt-then-MAC envelope: "GCS1" | IV (16) | AES-256-CBC(PKCS7) ciphertext | HMAC-SHA256 (32)
    /// over magic+IV+ciphertext. Encryption and MAC keys are derived from the 32-byte data key.
    /// </summary>
    public static class SecureEnvelope
    {
        static readonly byte[] Magic = Encoding.ASCII.GetBytes("GCS1");
        const int IvLength = 16, MacLength = 32;

        public static byte[] Seal(byte[] plain, byte[] dataKey)
        {
            Derive(dataKey, out var encKey, out var macKey);
            var iv = new byte[IvLength];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(iv);
            byte[] cipher;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                aes.Key = encKey; aes.IV = iv;
                using (var enc = aes.CreateEncryptor()) cipher = enc.TransformFinalBlock(plain, 0, plain.Length);
            }
            var output = new byte[Magic.Length + IvLength + cipher.Length + MacLength];
            Buffer.BlockCopy(Magic, 0, output, 0, Magic.Length);
            Buffer.BlockCopy(iv, 0, output, Magic.Length, IvLength);
            Buffer.BlockCopy(cipher, 0, output, Magic.Length + IvLength, cipher.Length);
            using (var hmac = new HMACSHA256(macKey))
            {
                var mac = hmac.ComputeHash(output, 0, output.Length - MacLength);
                Buffer.BlockCopy(mac, 0, output, output.Length - MacLength, MacLength);
            }
            return output;
        }

        public static byte[] Open(byte[] sealedBytes, byte[] dataKey)
        {
            if (sealedBytes == null || sealedBytes.Length < Magic.Length + IvLength + 16 + MacLength)
                throw new CorruptDataException("File too short.");
            for (int i = 0; i < Magic.Length; i++)
                if (sealedBytes[i] != Magic[i]) throw new CorruptDataException("Unknown file format.");
            Derive(dataKey, out var encKey, out var macKey);
            using (var hmac = new HMACSHA256(macKey))
            {
                var expected = hmac.ComputeHash(sealedBytes, 0, sealedBytes.Length - MacLength);
                int diff = 0; // constant-time compare
                for (int i = 0; i < MacLength; i++) diff |= expected[i] ^ sealedBytes[sealedBytes.Length - MacLength + i];
                if (diff != 0) throw new CorruptDataException("Integrity check failed (damaged file or different key).");
            }
            var iv = new byte[IvLength];
            Buffer.BlockCopy(sealedBytes, Magic.Length, iv, 0, IvLength);
            int cipherLength = sealedBytes.Length - Magic.Length - IvLength - MacLength;
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.KeySize = 256; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    aes.Key = encKey; aes.IV = iv;
                    using (var dec = aes.CreateDecryptor()) return dec.TransformFinalBlock(sealedBytes, Magic.Length + IvLength, cipherLength);
                }
            }
            catch (CryptographicException e) { throw new CorruptDataException("Could not decrypt.", e); }
        }

        static void Derive(byte[] dataKey, out byte[] encKey, out byte[] macKey)
        {
            if (dataKey == null || dataKey.Length != 32) throw new ArgumentException("Data key must be 32 bytes.", nameof(dataKey));
            using (var hmac = new HMACSHA256(dataKey))
            {
                encKey = hmac.ComputeHash(Encoding.ASCII.GetBytes("glucocare.enc.v1"));
                macKey = hmac.ComputeHash(Encoding.ASCII.GetBytes("glucocare.mac.v1"));
            }
        }
    }
}
