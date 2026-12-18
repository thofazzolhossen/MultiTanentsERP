using FluentValidation;
using MultiTERP.Shared.Enums;

namespace MultiTERP.Application.Accounts;

public sealed class VoucherRequestValidator : AbstractValidator<VoucherRequest>
{
    public VoucherRequestValidator()
    {
        RuleFor(x => x.VoucherType)
            .IsInEnum();

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.VoucherDate)
            .NotEmpty()
            .WithMessage("Choose a voucher date.");

        RuleFor(x => x.Reference)
            .MaximumLength(100);

        RuleFor(x => x.Notes)
            .MaximumLength(2000);

        RuleFor(x => x.Lines)
            .NotNull()
            .WithMessage("Add at least two voucher lines.")
            .Must(lines => lines is { Count: >= 2 })
            .WithMessage("Add at least two voucher lines.")
            .Must(lines => lines is { Count: <= 100 })
            .WithMessage("A voucher can contain at most 100 lines.")
            .When(x => x.Lines is not null);

        RuleFor(x => x.Lines)
            .Must(lines => lines is { Count: >= 2 })
            .WithMessage("Add at least two voucher lines.")
            .When(x => x.Lines is null);

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(x => x.AccountId)
                .NotEmpty()
                .WithMessage("Choose a ledger account for every voucher line.");

            line.RuleFor(x => x.Description)
                .MaximumLength(500);

            line.RuleFor(x => x.DebitAmount)
                .GreaterThanOrEqualTo(0m)
                .WithMessage("Debit amounts cannot be negative.")
                .LessThanOrEqualTo(1_000_000_000m);

            line.RuleFor(x => x.CreditAmount)
                .GreaterThanOrEqualTo(0m)
                .WithMessage("Credit amounts cannot be negative.")
                .LessThanOrEqualTo(1_000_000_000m);

            line.RuleFor(x => x)
                .Must(x => Round(x.DebitAmount) > 0m != Round(x.CreditAmount) > 0m)
                .WithMessage("Each line must enter either a debit or a credit amount, not both or neither.");
        }).When(x => x.Lines is not null);

        RuleFor(x => x.Lines)
            .Must(lines => Round(lines!.Sum(line => line.DebitAmount)) == Round(lines.Sum(line => line.CreditAmount)))
            .WithMessage("Total debits must equal total credits.")
            .When(x => x.Lines is { Count: >= 2 } && AllLinesHaveSingleSide(x.Lines));

        RuleFor(x => x.Lines)
            .Must(lines => Round(lines!.Sum(line => line.DebitAmount)) > 0m)
            .WithMessage("Voucher total must be greater than zero.")
            .When(x => x.Lines is { Count: >= 2 } && AllLinesHaveSingleSide(x.Lines));
    }

    private static bool AllLinesHaveSingleSide(IReadOnlyCollection<VoucherLineRequest> lines) =>
        lines.All(line => Round(line.DebitAmount) > 0m != Round(line.CreditAmount) > 0m);

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
