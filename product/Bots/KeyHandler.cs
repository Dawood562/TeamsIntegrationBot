using System;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Linq;

namespace KeyHandler {
    public class KeyHandler {
        private string dbPath = "./Database/";
        private static string enKey = Environment.GetEnvironmentVariable("SchistoKey");

        public string getUserKey(string userID) {
            string userKey = "";



            return userKey;
        }


        public bool saveUserKey(string userID, string userKey) {
            bool success = false;

            return success;
        }
    
        /// <summary>
        /// Encrypts a string using AES with a pre-defined key found in the environment variable.
        /// Generates a unique IV per encryption and prepends it to the ciphertext.
        /// Returns an encoded string of format [IV (16 bytes)][Ciphertext].
        /// </summary>
        /// <param name="plainText">The string to encrypt (M).</param>
        /// <returns>Encoded IV+Ciphertext or empty string on failure.</returns>
        public static string encrypt(string M) {
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(enKey);
            enKey = "WM7TfPXSH0Msxpznp/ETiMu8CJJT7WA6MgmIXNxorrI=";

            // Cannot encrypt a null or empty string
            if (string.IsNullOrEmpty(M)) {
                return "";
            }

            byte[] ciphertextBytes;
            byte[] iv;

            string ciphertext = "";
            try {
                // Convert plaintext to bytes for block encoding
                byte[] plaintextBytes = Encoding.UTF8.GetBytes(M);

                // Create AES instance, using "using" because it needs disposing
                using (Aes aesAlgorithm = Aes.Create()) {

                    // Convert Base64-encoded key to bytes
                    aesAlgorithm.Key = Convert.FromBase64String(enKey);

                    // Generate Initial Value
                    aesAlgorithm.GenerateIV();
                    iv = aesAlgorithm.IV;
                    aesAlgorithm.Mode = CipherMode.CBC;
                    aesAlgorithm.Padding = PaddingMode.PKCS7;

                    // Create encryptor object
                    ICryptoTransform encryptor = aesAlgorithm.CreateEncryptor(aesAlgorithm.Key, aesAlgorithm.IV);
                    // Encrypt the data as a single block
                    ciphertextBytes = encryptor.TransformFinalBlock(plaintextBytes, 0, plaintextBytes.Length);
                }

                // Combine Initial Value and Ciphertext for storage and decryption
                byte[] resultBytes = iv.Concat(ciphertextBytes).ToArray();
                // Convert to Base64 for storage
                ciphertext = Convert.ToBase64String(resultBytes);
            
            // Catch encryption-specific error
            } catch (CryptographicException cryptoEx) {
                Console.WriteLine($"A cryptographic error occurred during encryption: {cryptoEx.Message}");
                // Log full exception
                Console.WriteLine(cryptoEx.ToString());
                return "";
            // General errors
            } catch (Exception ex) {
                Console.WriteLine($"The encryption failed unexpectedly. {ex}");
                return "";
            }
            return ciphertext;
        }


        /// <summary>
        /// Decrypts a string using AES with a pre-defined key found in the environment variable.
        /// Returns a decoded UTF-8 string.
        /// </summary>
        /// <param name="plainText">The string to decrypt (C).</param>
        /// <returns>UTF-8 plaintext or empty string on failure.</returns>
        public static string decrypt(string C) {
            Console.WriteLine("----------------------------------------");
            Console.WriteLine(enKey);
            enKey = "WM7TfPXSH0Msxpznp/ETiMu8CJJT7WA6MgmIXNxorrI=";

            // Cannot decrypt a null or empty string
            if (string.IsNullOrEmpty(C)) {
                Console.WriteLine("Error: Ciphertext is null or empty.");
                return "";
            }
            string plaintext = "";

            byte[] keyBytes;
            byte[] encryptedBytes; // ciphertext + IV

            try
            {    
                // Decode Base64-encoded ciphertext (IV + Ciphertext) to bytes
                try {
                    encryptedBytes = Convert.FromBase64String(C);
                } catch (FormatException ex) {
                    Console.WriteLine($"Failed to decode Base64 ciphertext: {ex.Message}. Ensure ciphertext is valid Base64.");
                    // Log full exception: ex.ToString()
                    return ""; // Or throw a custom exception
                }

                // Extract bytes of the IV and the encrypted text
                // AES block size is 128 bits = 16 bytes
                const int ivSize = 16;
                // Separate them
                byte[] iv = new byte[ivSize];
                byte[] ciphertextBytes = new byte[encryptedBytes.Length - ivSize];

                // Copy IV from the beginning of the decoded data
                Buffer.BlockCopy(encryptedBytes, 0, iv, 0, ivSize);
                // Copy the remaining bytes as the actual ciphertext
                Buffer.BlockCopy(encryptedBytes, ivSize, ciphertextBytes, 0, ciphertextBytes.Length);

                // Create AES instance
                using (Aes aesAlgorithm = Aes.Create()) {
                    // Configure AES using config from encryption
                    aesAlgorithm.Key = Convert.FromBase64String(enKey);
                    aesAlgorithm.IV = iv;
                    aesAlgorithm.Mode = CipherMode.CBC; // Used in encryption
                    aesAlgorithm.Padding = PaddingMode.PKCS7; // Used in encryption

                    // Create a decryptor
                    ICryptoTransform decryptor = aesAlgorithm.CreateDecryptor(aesAlgorithm.Key, aesAlgorithm.IV);

                    // Decrypt
                    byte[] plaintextBytes;
                    plaintextBytes = decryptor.TransformFinalBlock(ciphertextBytes, 0, ciphertextBytes.Length);
                    // Convert bytes to string
                    plaintext = Encoding.UTF8.GetString(plaintextBytes);
                }
            // Catch decryption-specific errors
            } catch (CryptographicException cryptoEx) {
                Console.WriteLine($"A cryptographic error occurred during decryption: {cryptoEx.Message}");
                Console.WriteLine(cryptoEx.ToString());
                return "";
            // General errors
            } catch (Exception ex) {
                Console.WriteLine($"The decryption failed unexpectedly. {ex}");
                return "";
            }
            return plaintext;
        }
    }
}