using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Engagement.Domain;

/// <summary>
/// One message a shopper sends from the contact page. It needs a name, the text and at
/// least one way to answer, so support can always reply.
/// </summary>
internal sealed class ContactMessage : AggregateRoot<ContactMessageId>
{
    private ContactMessage() : base(default)
    {
        Name = string.Empty;
        Text = string.Empty;
    }

    private ContactMessage(ContactMessageId id, string name, string? phone, string? email, string? subject, string text)
        : base(id)
    {
        Name = ValidateName(name);
        Phone = Normalize(phone, 30, nameof(phone));
        Email = Normalize(email, 200, nameof(email));
        Subject = Normalize(subject, 200, nameof(subject));
        Text = ValidateText(text);
        if (Phone is null && Email is null)
            throw new InvalidOperationException("برای پاسخ‌دادن، شمارهٔ تماس یا ایمیل لازم است.");
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public string Name { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Subject { get; private set; }
    public string Text { get; private set; }
    public bool IsHandled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static ContactMessage Create(string name, string? phone, string? email, string? subject, string text) =>
        new(ContactMessageId.New(), name, phone, email, subject, text);

    public void SetHandled(bool handled) => IsHandled = handled;

    private static string ValidateName(string value)
    {
        var name = Guard.NotEmpty(value, nameof(value)).Trim();
        return name.Length <= 120 ? name : throw new ArgumentOutOfRangeException(nameof(value));
    }

    private static string ValidateText(string value)
    {
        var text = Guard.NotEmpty(value, nameof(value)).Trim();
        if (text.Length is < 10 or > 2000) throw new ArgumentOutOfRangeException(nameof(value));
        return text;
    }

    private static string? Normalize(string? value, int max, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = value.Trim();
        return clean.Length <= max ? clean : throw new ArgumentOutOfRangeException(name);
    }
}
