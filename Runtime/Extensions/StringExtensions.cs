namespace Sanctuary.Extensions
{
    public static class StringExtensions
    {
        /// <summary>
        /// Checks if a string is Null or white space.
        /// </summary>
        public static bool IsNullOrWhiteSpace(this string value) => string.IsNullOrWhiteSpace(value);

        /// <summary>
        /// Checks if a string is Null or empty.
        /// </summary>
        public static bool IsNullOrEmpty(this string value) => string.IsNullOrEmpty(value);

        /// <summary>
        /// Checks if a string contains null, empty or white space.
        /// </summary>
        public static bool IsBlank(this string value) => value.IsNullOrWhiteSpace() || value.IsNullOrEmpty();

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

        #region Rich Text Extensions

        /// <summary>
        /// Applies rich text color formatting to the specified text.
        /// </summary>
        /// <param name="text">The text to be formatted with the specified color.</param>
        /// <param name="color">The color to apply to the text, specified as a string. This must be a valid unity color.</param>
        /// <returns>The input text wrapped in rich text color tags, suitable for use in Unity UI elements that support rich text. </returns>
        public static string RichColor(this string text, UnityEngine.Color color) => $"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGBA(color)}>{text}</color>";

        /// <summary>
        /// Applies rich text color formatting to the specified text.
        /// </summary>
        /// <param name="text">The text to be formatted with the specified color.</param>
        /// <param name="color">The color to apply to the text, specified as a string. This can be a color name or a hexadecimal color code.</param>
        /// <returns>The input text wrapped in rich text color tags, suitable for use in Unity UI elements that support rich text. </returns>
        public static string RichColor(this string text, string color) => $"<color={color}>{text}</color>";

        /// <summary>
        /// Formats the specified text with a size tag for rich text rendering.
        /// </summary>
        /// <param name="text">The text to be formatted.</param>
        /// <param name="size">The size to apply to the text. Must be a positive integer.</param>
        /// <returns>A string containing the text wrapped in a size tag for rich text formatting.</returns>
        public static string RichSize(this string text, int size) => $"<size={size}>{text}</size>";

        /// <summary>
        /// Converts the specified text to a bold HTML representation.
        /// </summary>
        /// <param name="text">The text to be wrapped in bold HTML tags. Cannot be null.</param>
        /// <returns>A string containing the original text wrapped in HTML bold tags.</returns>
        public static string RichBold(this string text) => $"<b>{text}</b>";

        /// <summary>
        /// Converts the specified text to an HTML italicized string.
        /// </summary>
        /// <param name="text">The text to be wrapped in HTML italic tags.</param>
        /// <returns>A string formatted with HTML italic tags, representing the italicized version of the input text.</returns>
        public static string RichItalic(this string text) => $"<i>{text}</i>";

        /// <summary>
        /// Formats the specified text with HTML underline tags.
        /// </summary>
        /// <param name="text">The text to be underlined. Cannot be null.</param>
        /// <returns>A string with the input text wrapped in HTML underline tags.</returns>
        public static string RichUnderline(this string text) => $"<u>{text}</u>";

        /// <summary>
        /// Applies a strikethrough effect to the specified text using HTML tags.
        /// </summary>
        /// <param name="text">The text to which the strikethrough effect will be applied. Cannot be null.</param>
        /// <returns>A string with the strikethrough effect applied, enclosed in HTML <c>&lt;s&gt;</c> tags.</returns>
        public static string RichStrikethrough(this string text) => $"<s>{text}</s>";

        /// <summary>
        /// Formats the specified text with the given font style.
        /// </summary>
        /// <param name="text">The text to be formatted.</param>
        /// <param name="font">The font style to apply to the text.</param>
        /// <returns>A string representing the text formatted with the specified font style.</returns>
        public static string RichFont(this string text, string font) => $"<font={font}>{text}</font>";

        /// <summary>
        /// Formats the specified text with an alignment tag.
        /// </summary>
        /// <remarks>The method wraps the input text with an HTML-like alignment tag using the specified
        /// alignment value. This can be used to format text for display purposes in environments that support such
        /// tags.</remarks>
        /// <param name="text">The text to be formatted with the alignment tag.</param>
        /// <param name="align">The alignment value to apply, such as "left", "right", or "center".</param>
        /// <returns>A string containing the original text wrapped in an alignment tag.</returns>
        public static string RichAlign(this string text, string align) => $"<align={align}>{text}</align>";

        /// <summary>
        /// Applies a gradient color effect to the specified text using the provided start and end colors.
        /// </summary>
        /// <param name="text">The text to which the gradient effect will be applied.</param>
        /// <param name="color1">The starting color of the gradient. Must be a valid color string.</param>
        /// <param name="color2">The ending color of the gradient. Must be a valid color string.</param>
        /// <returns>A string formatted with a gradient color effect applied to the specified text.</returns>
        public static string RichGradient(this string text, string color1, string color2) => $"<gradient={color1},{color2}>{text}</gradient>";

        /// <summary>
        /// Applies a rotation transformation to the specified text.
        /// </summary>
        /// <param name="text">The text to which the rotation will be applied.</param>
        /// <param name="angle">The angle, in degrees, by which the text should be rotated.</param>
        /// <returns>A string representing the text with the specified rotation applied.</returns>
        public static string RichRotation(this string text, float angle) => $"<rotate={angle}>{text}</rotate>";

        /// <summary>
        /// Inserts a specified amount of space into the given text.
        /// </summary>
        /// <param name="text">The text to which the space will be added.</param>
        /// <param name="space">The amount of space to insert, specified as a floating-point value.</param>
        /// <returns>A new string with the specified space inserted into the original text.</returns>
        public static string RichSpace(this string text, float space) => $"<space={space}>{text}</space>";

        #endregion
    }
}