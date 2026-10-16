namespace OnlineShop.Shared.Seedwork;

public interface IStronglyTypedId<out TValue> where TValue : notnull
{
    TValue Value { get; }
}
