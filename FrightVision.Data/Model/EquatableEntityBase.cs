namespace FrightVision.Data.Model
{
    public abstract class EquatableEntityBase : ICloneable
    {
        public static bool operator ==(EquatableEntityBase modified, EquatableEntityBase original)
        {
            var modifiedPropertyValues = modified
                                .GetType()
                                .GetProperties()
                                .Select(p => p.GetValue(modified));
            var originalPropertyValues = original
                                .GetType()
                                .GetProperties()
                                .Select(p => p.GetValue(original));

            return modifiedPropertyValues.SequenceEqual(originalPropertyValues);
        }

        public static bool operator !=(EquatableEntityBase old, EquatableEntityBase modified)
        {
            return !(old == modified);
        }

        public object Clone()
        {
            return MemberwiseClone();
        }

        public override bool Equals(object? obj)
        {
            if (obj == null)
                return false;

            return this == (EquatableEntityBase)obj;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }
    }
}
