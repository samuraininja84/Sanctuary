using System;

namespace Sanctuary.Tracking
{
    [Serializable]
    public struct SaveIdentifier : IComparable<SaveIdentifier>, IEquatable<SaveIdentifier>
    {
        public string signature;
        public IdentifierType identifierType;

        /// <summary>
        /// The signature used to match save slots and find the appropriate SaveManager for saving and loading data.
        /// This can be a prefix, suffix, substring, exact match, or regex pattern depending on the IdentifierType.
        /// </summary>
        public readonly string Signature => signature;

        /// <summary>
        /// The type of identifier used to match save slots. 
        /// This can be used to determine how the identifier is compared against save slot IDs when saving or loading data.
        /// </summary>
        public readonly IdentifierType Type => identifierType;

        public readonly bool Initialized => !string.IsNullOrEmpty(signature);

        public static SaveIdentifier Create(string signature, IdentifierType identifierType) => new(signature, identifierType);

        private SaveIdentifier(string signature, IdentifierType type)
        {
            this.signature = signature ?? throw new ArgumentNullException(nameof(signature), "Signature cannot be null.");
            identifierType = type;
        }

        public static bool operator ==(SaveIdentifier left, SaveIdentifier right) => left.Equals(right);
        public static bool operator !=(SaveIdentifier left, SaveIdentifier right) => !left.Equals(right);

        public readonly bool Matches(string name) => identifierType switch
        {
            IdentifierType.Prefix => name.StartsWith(signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Suffix => name.EndsWith(signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Contains => name.Contains(signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Exact => string.Equals(name, signature, StringComparison.OrdinalIgnoreCase),
            IdentifierType.Pattern => System.Text.RegularExpressions.Regex.IsMatch(name, signature),
            _ => throw new ArgumentOutOfRangeException()
        };

        public SaveIdentifier WithSignature(string signature)
        {
            this.signature = signature ?? throw new ArgumentNullException(nameof(signature), "Signature cannot be null.");
            return this;
        }

        public SaveIdentifier WithIdentifierType(IdentifierType identifierType)
        {
            this.identifierType = identifierType;
            return this;
        }

        public readonly int CompareTo(SaveIdentifier other) => GetHashCode().CompareTo(other.GetHashCode());

        public readonly override bool Equals(object obj) => obj is SaveIdentifier other && Equals(other);

        public readonly bool Equals(SaveIdentifier other) => string.Compare(other.signature, signature, StringComparison.OrdinalIgnoreCase) == 0 && other.identifierType == identifierType;

        public readonly override int GetHashCode() => HashCode.Combine(signature, identifierType);

        public readonly override string ToString() => "Identifier: " + signature + " (" + identifierType.ToString() + ")";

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
}
