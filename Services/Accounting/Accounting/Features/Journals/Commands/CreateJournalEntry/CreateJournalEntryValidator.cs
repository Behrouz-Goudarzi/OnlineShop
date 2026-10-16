using FluentValidation;

namespace OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;

internal sealed class CreateJournalEntryValidator : AbstractValidator<CreateJournalEntryRequest>
{
    public CreateJournalEntryValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.AccountId).NotEmpty();
            line.RuleFor(x => x.Debit).GreaterThanOrEqualTo(0);
            line.RuleFor(x => x.Credit).GreaterThanOrEqualTo(0);
            line.RuleFor(x => x).Must(x => (x.Debit > 0) ^ (x.Credit > 0));
        });
    }
}
