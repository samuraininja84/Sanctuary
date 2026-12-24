using System.Collections.Generic;

namespace Sanctuary.Extensions
{
    public static class DictionaryExtensions
    {
        /// <summary>
        /// Replaces the contents of the target dictionary with copies of all key-value pairs from the source dictionary.
        /// </summary>
        /// <remarks>Creates a shallow copy of the source dictionary's key-value pairs.</remarks>
        /// <typeparam name="TKey">The type of the keys in the dictionaries.</typeparam>
        /// <typeparam name="TValue">The type of the values in the dictionaries.</typeparam>
        /// <param name="target">The dictionary to clear and populate.</param>
        /// <param name="source">The dictionary whose key-value pairs are copied.</param>
        public static void Clone<TKey, TValue>(this Dictionary<TKey, TValue> target, Dictionary<TKey, TValue> source)
        {
            // Clear the target dictionary before cloning
            target.Clear();

            // Add all key-value pairs from the source dictionary to the target dictionary
            foreach (var kvp in source) target[kvp.Key] = kvp.Value;
        }
    }
}