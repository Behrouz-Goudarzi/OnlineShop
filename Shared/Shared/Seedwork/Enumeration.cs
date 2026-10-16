namespace OnlineShop.Shared.Seedwork;

public abstract class Enumeration : IComparable
{
    protected Enumeration(int id, string name, string title)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        Id = id;
        Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("Enumeration name cannot be empty.", nameof(name))
            : name;
        Title = string.IsNullOrWhiteSpace(title)
            ? throw new ArgumentException("Enumeration title cannot be empty.", nameof(title))
            : title;
    }

    public int Id { get; }
    public string Name { get; }
    public string Title { get; }

    public int CompareTo(object? other) => other is Enumeration value ? Id.CompareTo(value.Id) : 1;
    public override string ToString() => Name;
    public override bool Equals(object? obj) => obj is Enumeration other && GetType() == other.GetType() && Id == other.Id;
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Enumeration? left, Enumeration? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    public static bool operator !=(Enumeration? left, Enumeration? right) => !(left == right);

    public static IEnumerable<T> GetAll<T>() where T : Enumeration =>
        typeof(T).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
            .Where(field => field.FieldType == typeof(T))
            .Select(field => (T)field.GetValue(null)!)
            .Concat(typeof(T).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly)
                .Where(property => property.PropertyType == typeof(T) && property.GetMethod is not null)
                .Select(property => (T)property.GetValue(null)!));

    public static T FromValue<T>(int value) where T : Enumeration
    {
        return GetAll<T>().SingleOrDefault(item => item.Id == value)
        ?? throw new InvalidOperationException($"'{value}' is not a valid {typeof(T).Name} value.");
    }

    public static T FromName<T>(string name) where T : Enumeration =>
        GetAll<T>().SingleOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new InvalidOperationException($"'{name}' is not a valid {typeof(T).Name} name.");
}
