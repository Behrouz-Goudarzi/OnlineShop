namespace OnlineShop.Services.Payments.Domain.Transactions.Enumerations;

internal enum PaymentStartAttemptStatus
{
    InProgress = 1,
    OutcomeUnknown = 2,
    Started = 3,
    Completed = 4,
    Rejected = 5
}
