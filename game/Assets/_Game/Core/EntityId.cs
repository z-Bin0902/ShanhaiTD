using System;
using System.Globalization;

namespace ShanhaiTD.Core
{
    /// <summary>A session-local, strongly typed entity identifier.</summary>
    public readonly struct EntityId : IEquatable<EntityId>, IComparable<EntityId>
    {
        public static readonly EntityId None = default;

        public EntityId(ulong value)
        {
            if (value == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Entity id zero is reserved for None.");
            }

            Value = value;
        }

        public ulong Value { get; }

        public bool IsValid => Value != 0;

        public int CompareTo(EntityId other) => Value.CompareTo(other.Value);

        public bool Equals(EntityId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is EntityId other && Equals(other);

        public override int GetHashCode() => Value.GetHashCode();

        public override string ToString() => IsValid
            ? Value.ToString(CultureInfo.InvariantCulture)
            : "None";

        public static bool operator ==(EntityId left, EntityId right) => left.Equals(right);

        public static bool operator !=(EntityId left, EntityId right) => !left.Equals(right);
    }
}
