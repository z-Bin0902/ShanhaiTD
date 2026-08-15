using System;

namespace ShanhaiTD.Content
{
    /// <summary>An ordinal, case-sensitive identifier for authored game content.</summary>
    public readonly struct ContentId : IEquatable<ContentId>, IComparable<ContentId>
    {
        public static readonly ContentId None = default;

        public ContentId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Content id cannot be empty or whitespace.", nameof(value));
            }

            Value = value;
        }

        public string Value { get; }

        public bool IsValid => !string.IsNullOrEmpty(Value);

        public int CompareTo(ContentId other) => string.Compare(Value, other.Value, StringComparison.Ordinal);

        public bool Equals(ContentId other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is ContentId other && Equals(other);

        public override int GetHashCode()
        {
            if (Value == null)
            {
                return 0;
            }

            unchecked
            {
                var hash = 2166136261u;
                for (var index = 0; index < Value.Length; index++)
                {
                    hash ^= Value[index];
                    hash *= 16777619u;
                }

                return (int)hash;
            }
        }

        public override string ToString() => Value ?? "None";

        public static bool operator ==(ContentId left, ContentId right) => left.Equals(right);

        public static bool operator !=(ContentId left, ContentId right) => !left.Equals(right);
    }
}
