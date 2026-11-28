using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Identity.Domain.Addresses;

/// <summary>
/// One entry in a customer's address book. The owner is the aggregate key: no lookup by id alone is
/// ever enough, which is what keeps one customer from reading another's address (IDOR).
/// </summary>
public sealed class CustomerAddress : AggregateRoot<Guid>
{
    private CustomerAddress() : base(default) { }

    private CustomerAddress(Guid id, Guid userId, string receiverName, string phone, string province, string city,
        string postalCode, string line1, string? note) : base(id)
    {
        UserId = userId;
        Apply(receiverName, phone, province, city, postalCode, line1, note);
    }

    public Guid UserId { get; private set; }
    public string ReceiverName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Province { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    /// <summary>Ten digits, Persian and Arabic digits already normalized to ASCII.</summary>
    public string PostalCode { get; private set; } = string.Empty;
    public string Line1 { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    public bool IsDefault { get; private set; }

    public static CustomerAddress Create(Guid userId, string receiverName, string phone, string province, string city,
        string postalCode, string line1, string? note = null)
    {
        if (userId == Guid.Empty) throw new ArgumentException("The owner is required.", nameof(userId));
        return new CustomerAddress(Guid.NewGuid(), userId, receiverName, phone, province, city, postalCode, line1, note);
    }

    public void Update(string receiverName, string phone, string province, string city, string postalCode, string line1,
        string? note) => Apply(receiverName, phone, province, city, postalCode, line1, note);

    public void MarkDefault() => IsDefault = true;
    public void ClearDefault() => IsDefault = false;

    private void Apply(string receiverName, string phone, string province, string city, string postalCode, string line1,
        string? note)
    {
        ReceiverName = Required(receiverName, 120, "نام تحویل‌گیرنده");
        Phone = NormalizePhone(phone);
        Province = Required(province, 120, "استان");
        City = Required(city, 120, "شهر");
        PostalCode = NormalizePostalCode(postalCode);
        Line1 = Required(line1, 400, "نشانی");
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    private static string Required(string? value, int max, string label) => AddressRules.Required(value, max, label);

    private static string NormalizePhone(string? value) => AddressRules.NormalizePhone(value);

    private static string NormalizePostalCode(string? value) => AddressRules.NormalizePostalCode(value);

    /// <summary>City comparison ignores Arabic/Persian yeh and kaf differences and surrounding space.</summary>
    public static string NormalizeCity(string? value) => AddressRules.NormalizeCity(value);
}
