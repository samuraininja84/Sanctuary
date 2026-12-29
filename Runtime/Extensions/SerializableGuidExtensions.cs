using System;
using Sanctuary.Core;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace Sanctuary
{
	public static class SerializableGuidExtensions
	{
		/// <summary>
		/// Deterministic way of generating Guid. The same string outputs the same Guid.
		/// </summary>
		/// <param name="key">Input string.</param>
		/// <returns>Deterministic Guid.</returns>
		public static SerializableGuid Compute(string key) => Compute((ReadOnlySpan<char>)key);

		/// <summary>
		/// Deterministic way of generating Guid. The same span outputs the same Guid.
		/// </summary>
		/// <param name="span">Input span.</param>
		/// <returns>Deterministic Guid.</returns>
		public static unsafe SerializableGuid Compute(ReadOnlySpan<char> span)
		{
			Hash128 hash;

			fixed (char* charsPtr = span)
			{
				var array = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<ushort>(charsPtr, span.Length, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
				// Aliased arrays carry no safety handle; without one, any read throws under collections checks (editor / development builds).
				NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref array, AtomicSafetyHandle.GetTempMemoryHandle());
#endif
				hash = Hash128.Compute(array);
			}

			return UnsafeUtility.As<Hash128, SerializableGuid>(ref hash);
		}

        /// <summary>
        /// Determines whether a string is a valid 32-character hexadecimal GUID.
        /// </summary>
        /// <remarks>Invalid values are reported as warnings.</remarks>
        /// <param name="input">The string to validate.</param>
        /// <param name="parsedGuid"The parsed <see cref="Guid"/> if the input is valid; otherwise, <see cref="Guid.Empty"/>.</param>
        /// <returns><see langword="true"/> if the string contains exactly 32 hexadecimal characters; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseGUID(string input, out Guid parsedGuid)
        {
            // Initialize the parsed GUID to an empty value
            parsedGuid = Guid.Empty;

            // Check if the GUID is null or empty and log a warning if it is
            if (string.IsNullOrEmpty(input))
            {
                // Log a warning indicating that the clipboard does not contain a valid GUID
                Debug.LogWarning("String in clipboard is null or empty. Please copy a valid GUID.");

                // Return early as this GUID cannot be used
                return false;
            }

            // Validate the GUID length to ensure it is exactly 32 characters long (representing a 128-bit GUID in hexadecimal format).
            bool matchesLength = input.Length == 32;
            if (!matchesLength)
            {
                // Get the character count of the invalid GUID for logging purposes
                int charCount = input?.Length ?? 0;

                // Log as warning for the GUID length
                Debug.LogWarning($"Invalid GUID length in clipboard: {input} | {charCount} characters. Please copy a valid GUID.");

                // Return early as this GUID cannot be used
                return false;
            }

            // Validate the GUID format using a regular expression to ensure it consists of only hexadecimal characters (0-9, A-F, a-f).
            bool matchesPattern = System.Text.RegularExpressions.Regex.IsMatch(input, @"^[0-9A-Fa-f]+$");
            if (!matchesPattern)
            {
                // Log as warning for the GUID format
                Debug.LogWarning($"Invalid GUID format in clipboard: {input}. Please copy a valid GUID.");

                // Return early as this GUID cannot be used
                return false;
            }

            // If the GUID is valid, parse it into a Guid object for further use
            parsedGuid = Guid.ParseExact(input, "N");

            // Return true to indicate that the GUID is valid and has been successfully parsed
            return true;
        }
    }
}