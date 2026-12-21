namespace Sanctuary.Extensions
{
    public static class StringExtensions
    {
        /// <summary>
        /// Computes the FNV-1a hash for the input string. 
        /// The FNV-1a hash is a non-cryptographic hash function known for its speed and good distribution properties.
        /// Useful for creating Dictionary keys instead of using strings.
        /// https://en.wikipedia.org/wiki/Fowler%E2%80%93Noll%E2%80%93Vo_hash_function
        /// </summary>
        /// <param name="str">The input string to hash.</param>
        /// <returns>An integer representing the FNV-1a hash of the input string.</returns>
        public static int ComputeFNV1aHash(this string str)
        {
            // Initialize the FNV-1a hash value with the FNV offset basis
            uint hash = 2166136261;

            // Iterate over each character in the string, updating the hash value
            foreach (char c in str) hash = (hash ^ c) * 16777619;

            // Return the hash as an unchecked integer to avoid overflow exceptions
            return unchecked((int)hash);
        }

        /// <summary>
        /// Converts a byte array to its hexadecimal string representation.
        /// </summary>
        /// <param name="bytes">The byte array to convert.</param>
        /// <returns>A string representing the hexadecimal values of the byte array.</returns>
        public static string ToHexString(this byte[] bytes)
        {
            // Create a StringBuilder with an initial capacity of twice the length of the byte array
            var sb = new System.Text.StringBuilder(bytes.Length * 2);

            // Convert each byte to its hexadecimal representation and append it to the StringBuilder
            foreach (var b in bytes) sb.Append(b.ToString("x2"));

            // Return the hexadecimal string representation of the byte array
            return sb.ToString();
        }

        /// <summary>
        /// Converts a file size to a human-readable string using binary size units.
        /// </summary>
        /// <remarks>
        /// Uses binary size units for Windows platforms and decimal size units for other platforms. 
        /// Both formats use a variation of KB, MB, GB, etc. for sizes greater than 1 KB.
        /// </remarks>
        /// <param name="bytes">The file size, in bytes.</param>
        /// <returns>The file size formatted with two decimal places and the applicable unit, or "0 B" for a value of zero or less.</returns>
        public static string GetReadableFileSize(this long bytes)
        {
#if UNITY_EDITOR_WIN
            if (bytes < 1024) return bytes + " B";
            int exp = (int)(UnityEngine.Mathf.Log(bytes) / UnityEngine.Mathf.Log(1024));
            char pre = "KMGTPE"[exp - 1];
            return string.Format("{0:F1} {1}B", bytes / UnityEngine.Mathf.Pow(1024, exp), pre);
#else
            if (bytes < 1000) return bytes + " B";
            int exp = (int)(UnityEngine.Mathf.Log(bytes) / UnityEngine.Mathf.Log(1000));
            char pre = "kMGTPE"[exp - 1];
            return string.Format("{0:F1} {1}B", bytes / UnityEngine.Mathf.Pow(1000, exp), pre);
#endif
        }
    }
}