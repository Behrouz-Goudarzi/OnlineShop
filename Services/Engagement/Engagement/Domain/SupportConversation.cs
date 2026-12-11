namespace OnlineShop.Services.Engagement.Domain;

internal sealed class SupportConversation
{
    private SupportConversation() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CustomerId { get; private set; }
    public string Subject { get; private set; } = "";
    public bool Closed { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid Revision { get; private set; } = Guid.NewGuid();
    public List<SupportMessage> Messages { get; } = [];

    public static SupportConversation Start(Guid customerId, string subject, string text)
    {
        var conversation = new SupportConversation { CustomerId = customerId, Subject = subject.Trim() };
        conversation.Reply(customerId, false, text);
        return conversation;
    }

    public void Reply(Guid authorId, bool staff, string text)
    {
        if (Closed) throw new InvalidOperationException("گفت‌وگو بسته است.");
        Touch();
        Messages.Add(new SupportMessage(Id, authorId, staff, text.Trim(), UpdatedAt));
    }

    public void SetClosed(bool closed)
    {
        Closed = closed;
        Touch();
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        Revision = Guid.NewGuid();
    }
}

internal sealed class SupportMessage(Guid conversationId, Guid authorId, bool staff, string text, DateTimeOffset createdAt)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ConversationId { get; private set; } = conversationId;
    public Guid AuthorId { get; private set; } = authorId;
    public bool Staff { get; private set; } = staff;
    public string Text { get; private set; } = text;
    public DateTimeOffset CreatedAt { get; private set; } = createdAt;
}
