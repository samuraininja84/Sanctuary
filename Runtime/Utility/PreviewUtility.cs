using System;
using UnityEngine;

namespace Sanctuary.Utility
{
    /// <summary>
    /// Provides utility methods for encoding and decoding <see cref="Texture2D"/> objects to and from base64 strings.
    /// </summary>
    /// <remarks>
    /// This class is designed to facilitate the conversion of <see cref="Texture2D"/> objects to
    /// base64-encoded strings for storage or transmission, and to decode base64 strings back into <see cref="Texture2D"/> objects.
    /// </remarks>
    public static class PreviewUtility
    {
        /// <summary>
        /// Encode a Texture2D object to a base64 string
        /// </summary>
        /// <param name="previewImage"></param>
        /// <returns></returns>
        public static byte[] EncodePreview(Texture2D previewImage) => previewImage.EncodeToJPG();

        /// <summary>
        /// Decodes a Base64-encoded image into a texture.
        /// </summary>
        /// <remarks>Throws a <see cref="FormatException"/> when the Base64 string is invalid.</remarks>
        /// <param name="previewBytes">The byte array containing the image data.</param>
        /// <returns>A texture containing the decoded image, or <see langword="null"/> if the image could not be loaded.</returns>
        public static Texture2D DecodePreview(byte[] previewBytes) 
        {
            // Create a new texture and load the image from the byte array
            Texture2D previewImage = new(0, 0);

            // Load the image data into the texture and return it if successful
            if (ImageConversion.LoadImage(previewImage, previewBytes)) return previewImage;

            // Return null if the image could not be loaded
            return null;
        }
    }
}
