using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;

namespace Sanctuary.Tracking
{
    public readonly struct SaveManagerIdentifier : IComparable<SaveManagerIdentifier>, IEquatable<SaveManagerIdentifier>
    {
        private readonly SaveManager _manager;
        private readonly string _signature;
        private readonly IdentifierType _identifierType;
        // Remember to change this into a ISaveableBehaviour if you want to save the sources with the SaveManagerIdentifier
        private readonly HashSet<Object> _sources;

        /// <summary>
        /// The SaveManager associated with this identifier.
        /// </summary>
        public SaveManager Manager => _manager;

        /// <summary>
        /// The signature used to match save slots and find the appropriate SaveManager for saving and loading data.
        /// This can be a prefix, suffix, substring, exact match, or regex pattern depending on the IdentifierType.
        /// </summary>
        public string Signature => _signature;

        /// <summary>
        /// The type of identifier used to match save slots. 
        /// This can be used to determine how the identifier is compared against save slot IDs when saving or loading data.
        /// </summary>
        public IdentifierType Type => _identifierType;

        /// <summary>
        /// The sources associated with this SaveManagerIdentifier. 
        /// These sources can be used to determine which objects are related to this identifier, and can be used for filtering or other purposes.
        /// Can be null if the SaveManagerIdentifier was created without any sources.
        /// </summary>
        public HashSet<Object> Sources => _sources;

        public bool Initialized => _manager != null && !string.IsNullOrEmpty(_signature);

        public static SaveManagerIdentifier Create(SaveManager manager, string signature, IdentifierType identifierType, Object source = null) => new(manager, signature, identifierType, source);

        public static SaveManagerIdentifier Create(SaveManager manager, string signature, IdentifierType identifierType, IEnumerable<Object> sources) => new(manager, signature, identifierType, sources);

        private SaveManagerIdentifier(SaveManager manager, string signature, IdentifierType type, Object source)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager), "SaveManager cannot be null.");
            _signature = signature ?? throw new ArgumentNullException(nameof(signature), "Signature cannot be null.");
            _identifierType = type;
            _sources = new();
            if (source != null) _sources.Add(source);
        }

        private SaveManagerIdentifier(SaveManager manager, string signature, IdentifierType type, IEnumerable<Object> sources)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager), "SaveManager cannot be null.");
            _signature = signature ?? throw new ArgumentNullException(nameof(signature), "Signature cannot be null.");
            _identifierType = type;
            _sources = new();
            if (sources != null) foreach (var source in sources) _sources.Add(source);
        }

        public SaveManagerIdentifier AddSource(Object source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be added to this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot add a source to a ShardStoreSource that was created without a source list.");

            // Add the source to the list of sources associated with this ShardStoreSource
            _sources.Add(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public SaveManagerIdentifier AddSources(IEnumerable<Object> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be added to this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot add sources to a ShardStoreSource that was created without a source list.");

            // Add the sources to the list of sources associated with this ShardStoreSource
            foreach (var source in sources) _sources.Add(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public SaveManagerIdentifier RemoveSource(Object source)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be removed from this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot remove a source from a ShardStoreSource that was created without a source list.");

            // Remove the source from the list of sources associated with this ShardStoreSource
            _sources.Remove(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public SaveManagerIdentifier RemoveSources(IEnumerable<Object> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be removed from this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot remove sources from a ShardStoreSource that was created without a source list.");

            // Remove the sources from the list of sources associated with this ShardStoreSource
            foreach (var source in sources) _sources.Remove(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public SaveManagerIdentifier ReplaceSources(IEnumerable<Object> sources)
        {
            // If the source list is null, throw an exception to indicate that sources cannot be replaced in this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot replace sources in a ShardStoreSource that was created without a source list.");

            // Clear the existing sources and add the new sources to the list of sources associated with this ShardStoreSource
            _sources.Clear();

            // Add the new sources to the list of sources associated with this ShardStoreSource
            foreach (var source in sources) _sources.Add(source);

            // Return the current instance to allow for method chaining
            return this;
        }

        public SaveManagerIdentifier ClearSources()
        {
            // If the source list is null, throw an exception to indicate that sources cannot be cleared from this ShardStoreSource
            if (_sources == null) throw new InvalidOperationException("Cannot clear sources from a ShardStoreSource that was created without a source list.");

            // Clear the list of sources associated with this ShardStoreSource
            _sources.Clear();

            // Return the current instance to allow for method chaining
            return this;
        }

        public bool Contains(Object source) => _sources != null && _sources.Contains(source);

        public bool ContainsAny(IEnumerable<Object> sources)
        {
            if (_sources == null || _sources.Count == 0) return false;
            if (sources == null || sources.Empty()) return false;
            foreach (var source in sources) if (_sources.Contains(source)) return true;
            return false;
        }

        public bool ContainsAll(IEnumerable<Object> sources)
        {
            if (_sources == null || _sources.Count == 0) return false;
            if (sources == null || sources.Empty()) return false;
            foreach (var source in sources) if (!_sources.Contains(source)) return false;
            return true;
        }

        public bool Matches(string id) => _identifierType switch
        {
            IdentifierType.Prefix => id.StartsWith(_signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Suffix => id.EndsWith(_signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Contains => id.Contains(_signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Exact => string.Equals(id, _signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Pattern => System.Text.RegularExpressions.Regex.IsMatch(id, _signature),
            _ => throw new ArgumentOutOfRangeException()
        };

        public int CompareTo(SaveManagerIdentifier other) => GetHashCode().CompareTo(other.GetHashCode());

        public override bool Equals(object obj) => obj is SaveManagerIdentifier other && Equals(other);

        public bool Equals(SaveManagerIdentifier other) => string.Compare(other._signature, _signature, StringComparison.OrdinalIgnoreCase) == 0 && other._identifierType == _identifierType;

        public override int GetHashCode() => HashCode.Combine(_signature, _identifierType);

        public static bool operator ==(SaveManagerIdentifier left, SaveManagerIdentifier right) => left.Equals(right);

        public static bool operator !=(SaveManagerIdentifier left, SaveManagerIdentifier right) => !left.Equals(right);

        public override string ToString() => "Identifier: " + _signature + " (" + _identifierType.ToString() + ")" + " | " + "Sources: " + (_sources != null ? _sources.Count : 0);

        /// <summary>
        /// Specifies how an identifier is matched.
        /// </summary>
        public enum IdentifierType
        {
            /// <summary>
            /// Checks if the identifier is a prefix of the save slot ID.
            /// Compares OrdinalIgnoreCase and checks if the identifier matches the beginning of the save slot ID.
            /// </summary>
            Prefix,
            /// <summary>
            /// Checks if the identifier is a suffix of the save slot ID. 
            /// This means that the identifier must match the end of the save slot ID.
            /// Compares OrdinalIgnoreCase and checks if the identifier matches the end of the save slot ID.
            /// </summary>
            Suffix,
            /// <summary>
            /// Checks if the identifier is contained within the save slot ID. This is a simple substring match. 
            /// Compares OrdinalIgnoreCase and checks if the identifier is found anywhere within the save slot ID.
            /// </summary>
            Contains,
            /// <summary>
            /// Checks if the identifier exactly matches the save slot ID.
            /// Compares OrdinalIgnoreCase and checks if the identifier matches the entire save slot ID.
            /// </summary>
            Exact,
            /// <summary>
            /// Identifier is treated as a regular expression pattern. 
            /// The identifier will be matched against the save slot ID using regex matching.
            /// </summary>
            Pattern
        }
    }

    public static class SaveManagerIdentifierExtensions
    {
        public static HashSet<Object> ToHashset(this Object obj) => obj != null ? new HashSet<Object> { obj } : new();

        public static HashSet<Object> ToHashset(this IEnumerable<Object> objects) => objects != null ? new HashSet<Object>(objects) : new();

        public static bool Empty<T>(this IEnumerable<T> objects) => objects == null || !objects.GetEnumerator().MoveNext();
    }
}
