namespace OnlineShop.Shared.Contracts;

/// <summary>One address book entry as another module sees it. It never carries a password or a token.</summary>
public sealed record CustomerAddressSnapshot(Guid Id, Guid UserId, string ReceiverName, string Phone,
    string Province, string City, string PostalCode, string Line1, string? Note, bool IsDefault);

/// <summary>
/// The read side of the address book, used by checkout. A lookup always takes the owner, so an
/// address id on its own is never enough (IDOR).
/// </summary>
public interface ICustomerAddressReader
{
    Task<CustomerAddressSnapshot?> GetAsync(Guid addressId, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerAddressSnapshot>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
}
