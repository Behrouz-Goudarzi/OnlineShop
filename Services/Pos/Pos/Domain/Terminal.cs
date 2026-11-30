namespace OnlineShop.Services.Pos.Domain;

internal sealed class Terminal
{
    private Terminal() { Code = string.Empty; Name = string.Empty; }
    private Terminal(string code, string name)
    {
        Id = Guid.NewGuid();
        SetCode(code);
        Rename(name);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Terminal Create(string code, string name) => new(code, name);
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120) throw new ArgumentException("نام صندوق معتبر نیست.", nameof(name));
        Name = name.Trim();
    }
    public void Deactivate() => IsActive = false;

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 32) throw new ArgumentException("کد صندوق معتبر نیست.", nameof(code));
        Code = code.Trim().ToUpperInvariant();
    }
}
