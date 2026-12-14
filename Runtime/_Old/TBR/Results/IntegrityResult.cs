namespace Sanctuary 
{
    public readonly struct IntegrityResult
    {
        private readonly bool m_IsValid;
        private readonly IntegrityFailureReason m_Reason;

        public bool IsValid => m_IsValid;

        public IntegrityFailureReason Reason => m_Reason;

        public static IntegrityResult Valid() => new(true);

        public static IntegrityResult Fail(IntegrityFailureReason reason) => new(false, reason);

        public IntegrityResult(bool isValid, IntegrityFailureReason reason = IntegrityFailureReason.None)
        {
            m_IsValid = isValid;
            m_Reason = reason;
        }
    }

    public enum IntegrityFailureReason
    {
        None,
        /// <summary>
        /// The integrity data is missing.
        /// </summary>
        Missing,
        /// <summary>
        /// Indicates that the result is corrupted.
        /// </summary>
        Corrupted,
        /// <summary>
        /// The integrity file is incomplete.
        /// </summary>
        IncompleteFile,
        /// <summary>
        /// Indicates a foreign result.
        /// </summary>
        Foreign,
        /// <summary>
        /// Indicates that the result could not be read.
        /// </summary>
        Unreadable
    }
}