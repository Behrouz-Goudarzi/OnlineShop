# Accounting features

Accounting follows the same **aggregate-first, CQRS-second** vertical-slice convention as Catalog:

```text
Features/
  Accounts/
    Commands/CreateAccount/
    Queries/GetAccounts/
  Journals/
    Commands/CreateJournalEntry/
    Queries/GetTrialBalance/
```

Each slice keeps its request, handler, response, and endpoint together. Commands mutate an aggregate through the accounting persistence boundary; queries only project read models. HTTP routes are registered from `Accounting/Registration.cs` and are independent of folder names.
