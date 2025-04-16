using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Linq;

namespace KeyHandler {
    public class KeyHandler {
        private static string dbPath = "./Database/keys.db";
        private static string enKey = Environment.GetEnvironmentVariable("SchistoKey");


        /// <summary>
        /// Returns a user's API key given their user ID.
        /// </summary>
        /// <param name="userID">The user's (Microsoft Teams) ID</param>
        /// <returns>The decrypted token</returns>
        public static string getUserKey(string userID) {
            string userKey = "";

            try {
                // Use 'using' to ensure the connection is disposed correctly
                using (var connection = new SqliteConnection("Data Source="+dbPath)) {
                    connection.Open();

                    // Getting the key associated with the user's ID
                    string query = "SELECT enToken FROM keys WHERE userID=@userID;";

                    using (var command = new SqliteCommand(query, connection)) {
                        command.Parameters.AddWithValue("@userID", userID);
                        using (var reader = command.ExecuteReader()) {
                            // Check if a result was returned
                            if (reader.Read()) {
                                // If a result was returned, decrypt it
                                string enToken = reader.GetString(0);
                                userKey = decrypt(enToken);
                                return userKey;
                            } else {
                                return null;
                            }
                        }
                    }

                    connection.Close();
                }
            } catch (FileNotFoundException) {
                Console.WriteLine($"ERROR: Database file not found at '{dbPath}'.");
                Console.WriteLine("Ensure the file exists and 'Copy to Output Directory' is set correctly in its properties.");
            } catch (SqliteException ex) {
                Console.WriteLine($"SQLite Error: {ex.Message}");
                Console.WriteLine($"Error Code: {ex.SqliteErrorCode}");

            } catch (Exception ex) {
                Console.WriteLine($"An unexpected error occurred: {ex.Message}");
            }
            return null;
        }


        public static bool saveUserKey(string userID, string userKey) {
            try {
                // Use 'using' to ensure the connection is disposed correctly
                using (var connection = new SqliteConnection("Data Source="+dbPath)) {
                    connection.Open();

                    // Getting the key associated with the user's ID
                    string query = "INSERT OR REPLACE INTO keys (userId, enToken) VALUES (@userID, @userToken);";

                    using (var command = new SqliteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@userID", userID);
                        command.Parameters.AddWithValue("@userToken", encrypt(userKey));
                        int rowsAffected = command.ExecuteNonQuery();

                        if (rowsAffected == 1) {
                            return true;
                        } else {
                            return false;
                        }
                        connection.Close();
                    }
                }
            } catch (FileNotFoundException) {
                Console.WriteLine($"ERROR: Database file not found at '{dbPath}'.");
                Console.WriteLine("Ensure the file exists and 'Copy to Output Directory' is set correctly in its properties.");
                return false;
            } catch (SqliteException ex) {
                Console.WriteLine($"SQLite Error: {ex.Message}");
                Console.WriteLine($"Error Code: {ex.SqliteErrorCode}");
                return false;
            } catch (Exception ex) {
                Console.WriteLine($"An unexpected error occurred: {ex.Message}");
                return false;
            }
            return false;
        }
    
        /// <summary>
        /// Encrypts a string using AES with a pre-defined key found in the environment variable.
        /// Generates a unique IV per encryption and prepends it to the ciphertext.
        /// Returns an encoded string of format [IV (16 bytes)][Ciphertext].
        /// </summary>
        /// <param name="plainText">The string to encrypt (M).</param>
        /// <returns>Encoded IV+Ciphertext or empty string on failure.</returns>
        private static string encrypt(string M) {
            // Cannot encrypt a null or empty string
            if (string.IsNullOrEmpty(M)) {
                return "";
            }

            // Initialise variables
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
        private static string decrypt(string C) {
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