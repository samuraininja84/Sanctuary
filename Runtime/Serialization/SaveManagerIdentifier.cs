using System;

namespace Sanctuary.Serialization
{
    public readonly struct SaveManagerIdentifier : IComparable<SaveManagerIdentifier>, IEquatable<SaveManagerIdentifier>
    {
        private readonly SaveManager _manager;
        private readonly string _identifier;
        private readonly IdentifierType _identifierType;

        public SaveManager Manager => _manager;

        public string Identifier => _identifier;

        public IdentifierType Type => _identifierType;

        public static SaveManagerIdentifier Prefix(SaveManager manager, string identifier) => new(manager, identifier, IdentifierType.Prefix);
        public static SaveManagerIdentifier Suffix(SaveManager manager, string identifier) => new(manager, identifier, IdentifierType.Suffix);
        public static SaveManagerIdentifier Contains(SaveManager manager, string identifier) => new(manager, identifier, IdentifierType.Contains);
        public static SaveManagerIdentifier Pattern(SaveManager manager, string identifier) => new(manager, identifier, IdentifierType.Pattern);

        public static SaveManagerIdentifier Create(string identifier, IdentifierType identifierType, SaveManager manager) => new(manager, identifier, identifierType);

        private SaveManagerIdentifier(SaveManager manager, string identifier, IdentifierType identifierType) => (_manager, _identifier, _identifierType) = (manager, identifier, identifierType);

        public bool Matches(string id) => _identifierType switch
        {
            IdentifierType.Prefix => id.StartsWith(_identifier, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Suffix => id.EndsWith(_identifier, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Contains => id.Contains(_identifier, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Pattern => System.Text.RegularExpressions.Regex.IsMatch(id, _identifier),
            _ => throw new ArgumentOutOfRangeException()
        };

        public int CompareTo(SaveManagerIdentifier other) => GetHashCode().CompareTo(other.GetHashCode());

        public override bool Equals(object obj) => obj is SaveManagerIdentifier other && Equals(other);

        public bool Equals(SaveManagerIdentifier other)
        {
            if (other._identifier != _identifier) return false;
            if (other._identifierType != _identifierType) return false;
            if (!other._manager.Equals(_manager)) return false;
            return true;
        }

        public override int GetHashCode()
        {
            var hashCode = new HashCode();
            hashCode.Add(_identifier);
            hashCode.Add(_identifierType);
            hashCode.Add(_manager);
            return hashCode.ToHashCode();
        }

        public static bool operator ==(SaveManagerIdentifier left, SaveManagerIdentifier right) => left.Equals(right);

        public static bool operator !=(SaveManagerIdentifier left, SaveManagerIdentifier right) => !left.Equals(right);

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
            /// Identifier is treated as a regular expression pattern. 
            /// The identifier will be matched against the save slot ID using regex matching.
            /// </summary>
            Pattern
        }
    }
}
