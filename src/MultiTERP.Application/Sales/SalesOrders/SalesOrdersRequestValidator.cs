using FluentValidation;

namespace MultiTERP.Application.Sales;

public sealed class SalesOrderRequestValidator : AbstractValidator<SalesOrderRequest>
{
    public SalesOrderRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Give this sales order a title.")
            .MaximumLength(160);

        RuleFor(x => x.CustomerName)
            .NotEmpty().WithMessage("Enter the customer name.")
            .MaximumLength(200);

        RuleFor(x => x.CompanyName).MaximumLength(200);
        RuleFor(x => x.CustomerAddress).MaximumLength(500);
        RuleFor(x => x.CustomerPhone).MaximumLength(40);

        RuleFor(x => x.CustomerEmail)
            .MaximumLength(256)
            .EmailAddress().WithMessage("Enter a valid customer email address.")
            .When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail));

        RuleFor(x => x.IssueDate)
            .NotEmpty().WithMessage("Choose an order date.");

        RuleFor(x => x.DeliveryDate)
            .GreaterThanOrEqualTo(x => x.IssueDate)
            .WithMessage("Delivery date cannot be before the order date.")
            .When(x => x.DeliveryDate.HasValue);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3)
            .Matches("^[A-Za-z]{3}$")
            .WithMessage("Use a three-letter currency code such as USD.");

        RuleFor(x => x.DiscountAmount)
            .GreaterThanOrEqualTo(0m)
            .LessThanOrEqualTo(1_000_000_000m);

        RuleFor(x => x.TaxPercent)
            .InclusiveBetween(0m, 100m);

        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Terms).MaximumLength(4000);
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Add at least one line item.")
            .Must(items => items.Count <= 100).WithMessage("A sales order can have at most 100 line items.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Description)
                .NotEmpty().WithMessage("Describe every line item.")
                .MaximumLength(500);

            item.RuleFor(i => i.Quantity)
                .GreaterThan(0m)
                .LessThanOrEqualTo(1_000_000m);

            item.RuleFor(i => i.UnitPrice)
                .GreaterThanOrEqualTo(0m)
                .LessThanOrEqualTo(1_000_000_000m);
        });

        RuleFor(x => x.DiscountAmount)
            .LessThanOrEqualTo(x => x.Items.Sum(item => item.Quantity * item.UnitPrice))
            .WithMessage("Discount cannot be greater than the subtotal.")
            .When(x => x.Items.Count > 0);
    }
}

public sealed class CreateSalesInvoiceRequestValidator : AbstractValidator<CreateSalesInvoiceRequest>
{
    public CreateSalesInvoiceRequestValidator()
    {
        RuleFor(x => x.Mode)
            .NotEmpty().WithMessage("Choose partial or full invoicing.")
            .Must(mode =>
                string.Equals(mode, "Partial", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(mode, "Full", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Choose partial or full invoicing.");

        RuleFor(x => x.IssueDate)
            .NotEmpty().WithMessage("Choose an invoice date.");

        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.IssueDate)
            .WithMessage("Due date cannot be before the invoice date.")
            .When(x => x.DueDate.HasValue);

        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Add at least one quantity to invoice.")
            .When(x => !string.Equals(x.Mode, "Full", StringComparison.OrdinalIgnoreCase));

        RuleForEach(x => x.Items).ChildRules(line =>
        {
            line.RuleFor(i => i.SalesOrderItemId)
                .NotEmpty().WithMessage("Choose an order line to invoice.");
            line.RuleFor(i => i.Quantity)
                .GreaterThan(0m).WithMessage("Invoice quantity must be greater than zero.")
                .LessThanOrEqualTo(1_000_000m);
        });
    }
}
