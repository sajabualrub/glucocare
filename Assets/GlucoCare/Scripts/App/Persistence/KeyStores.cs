using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace GlucoCare.App.Persistence
{
    /// <summary>Holds the per-install data key (32 random bytes) used to encrypt the health store.</summary>
    public interface IKeyStore
    {
        /// <summary>Human-readable description for logs and documentation.</summary>
        string Description { get; }
        /// <summary>True when the key is protected by the platform (Android Keystore / iOS Keychain).</summary>
        bool IsPlatformProtected { get; }
        byte[] LoadOrCreateKey();
        void DeleteKey();
    }

    public static class KeyStoreFactory
    {
        public static IKeyStore Create(string directory)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidKeystoreKeyStore(directory);
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosKeychainKeyStore();
#else
            return new DevFileKeyStore(directory);
#endif
        }

        internal static byte[] NewKey()
        {
            var key = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(key);
            return key;
        }
    }

    /// <summary>
    /// DEVELOPMENT FALLBACK (Editor and desktop builds only): the key is a plain file next to the
    /// data, so the encryption here protects against casual reading and tests the full code path,
    /// but it is NOT real protection. Shipping builds on Android/iOS use the platform keystore.
    /// </summary>
    public sealed class DevFileKeyStore : IKeyStore
    {
        readonly string path;
        public DevFileKeyStore(string directory) => path = Path.Combine(directory, "glucocare.devkey");
        public string Description => "Development fallback: key file beside the data (not platform-protected)";
        public bool IsPlatformProtected => false;

        public byte[] LoadOrCreateKey()
        {
            if (File.Exists(path))
            {
                var existing = Convert.FromBase64String(File.ReadAllText(path).Trim());
                if (existing.Length == 32) return existing;
            }
            var key = KeyStoreFactory.NewKey();
            File.WriteAllText(path, Convert.ToBase64String(key));
            return key;
        }

        public void DeleteKey() { if (File.Exists(path)) File.Delete(path); }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Android: a non-exportable AES-256-GCM key lives in the Android Keystore ("AndroidKeyStore");
    /// it wraps the data key, and only the wrapped (encrypted) data key is written to app storage.
    /// NOT VERIFIED ON DEVICE in this phase (the Editor cannot run it).
    /// </summary>
    public sealed class AndroidKeystoreKeyStore : IKeyStore
    {
        const string Alias = "glucocare.datakey.v1";
        readonly string wrappedPath;
        public AndroidKeystoreKeyStore(string directory) => wrappedPath = Path.Combine(directory, "glucocare.key.wrapped");
        public string Description => "Android Keystore (AES-256-GCM wrapping key)";
        public bool IsPlatformProtected => true;

        public byte[] LoadOrCreateKey()
        {
            var wrappingKey = WrappingKey();
            if (File.Exists(wrappedPath))
            {
                var blob = File.ReadAllBytes(wrappedPath);
                var iv = new byte[12];
                var ct = new byte[blob.Length - 12];
                Buffer.BlockCopy(blob, 0, iv, 0, 12);
                Buffer.BlockCopy(blob, 12, ct, 0, ct.Length);
                using (var cipher = new AndroidJavaClass("javax.crypto.Cipher").CallStatic<AndroidJavaObject>("getInstance", "AES/GCM/NoPadding"))
                using (var spec = new AndroidJavaObject("javax.crypto.spec.GCMParameterSpec", 128, ToJava(iv)))
                {
                    cipher.Call("init", 2, wrappingKey, spec); // DECRYPT_MODE
                    return FromJava(cipher.Call<sbyte[]>("doFinal", ToJava(ct)));
                }
            }
            var key = KeyStoreFactory.NewKey();
            using (var cipher = new AndroidJavaClass("javax.crypto.Cipher").CallStatic<AndroidJavaObject>("getInstance", "AES/GCM/NoPadding"))
            {
                cipher.Call("init", 1, wrappingKey); // ENCRYPT_MODE; the keystore picks a random IV
                var iv = FromJava(cipher.Call<sbyte[]>("getIV"));
                var ct = FromJava(cipher.Call<sbyte[]>("doFinal", ToJava(key)));
                var blob = new byte[iv.Length + ct.Length];
                Buffer.BlockCopy(iv, 0, blob, 0, iv.Length);
                Buffer.BlockCopy(ct, 0, blob, iv.Length, ct.Length);
                File.WriteAllBytes(wrappedPath, blob);
            }
            return key;
        }

        public void DeleteKey() { if (File.Exists(wrappedPath)) File.Delete(wrappedPath); }

        static AndroidJavaObject WrappingKey()
        {
            var ks = new AndroidJavaClass("java.security.KeyStore").CallStatic<AndroidJavaObject>("getInstance", "AndroidKeyStore");
            ks.Call("load", (AndroidJavaObject)null);
            if (!ks.Call<bool>("containsAlias", Alias))
            {
                using (var generator = new AndroidJavaClass("javax.crypto.KeyGenerator").CallStatic<AndroidJavaObject>("getInstance", "AES", "AndroidKeyStore"))
                using (var builder = new AndroidJavaObject("android.security.keystore.KeyGenParameterSpec$Builder", Alias, 1 | 2))
                {
                    builder.Call<AndroidJavaObject>("setBlockModes", (object)new[] { "GCM" });
                    builder.Call<AndroidJavaObject>("setEncryptionPaddings", (object)new[] { "NoPadding" });
                    builder.Call<AndroidJavaObject>("setKeySize", 256);
                    generator.Call("init", builder.Call<AndroidJavaObject>("build"));
                    generator.Call<AndroidJavaObject>("generateKey");
                }
            }
            return ks.Call<AndroidJavaObject>("getKey", Alias, (AndroidJavaObject)null);
        }

        static sbyte[] ToJava(byte[] b) { var s = new sbyte[b.Length]; Buffer.BlockCopy(b, 0, s, 0, b.Length); return s; }
        static byte[] FromJava(sbyte[] s) { var b = new byte[s.Length]; Buffer.BlockCopy(s, 0, b, 0, s.Length); return b; }
    }
#endif

#if UNITY_IOS && !UNITY_EDITOR
    /// <summary>
    /// iOS: the data key is stored in the Keychain (kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly)
    /// via Assets/Plugins/iOS/GlucoCareKeychain.mm. NOT VERIFIED ON DEVICE in this phase.
    /// </summary>
    public sealed class IosKeychainKeyStore : IKeyStore
    {
        const string Account = "glucocare.datakey.v1";
        [DllImport("__Internal")] static extern string GlucoCare_KeychainRead(string account);
        [DllImport("__Internal")] static extern int GlucoCare_KeychainWrite(string account, string base64Value);
        [DllImport("__Internal")] static extern int GlucoCare_KeychainDelete(string account);

        public string Description => "iOS Keychain (this device only)";
        public bool IsPlatformProtected => true;

        public byte[] LoadOrCreateKey()
        {
            var stored = GlucoCare_KeychainRead(Account);
            if (!string.IsNullOrEmpty(stored)) return Convert.FromBase64String(stored);
            var key = KeyStoreFactory.NewKey();
            if (GlucoCare_KeychainWrite(Account, Convert.ToBase64String(key)) != 0)
                throw new InvalidOperationException("Could not store the data key in the Keychain.");
            return key;
        }

        public void DeleteKey() => GlucoCare_KeychainDelete(Account);
    }
#endif
}
