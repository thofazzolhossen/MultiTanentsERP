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

public sealed class CreateCustomerCollectionRequestValidator : AbstractValidator<CreateCustomerCollectionRequest>
{
    public CreateCustomerCollectionRequestValidator()
    {
        RuleFor(x => x.CollectionDate)
            .NotEmpty().WithMessage("Choose a collection date.");

        RuleFor(x => x.PaymentMethod).MaximumLength(60);
        RuleFor(x => x.Reference).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.Amount)
            .GreaterThan(0m).WithMessage("Collection amount must be greater than zero.")
            .LessThanOrEqualTo(1_000_000_000m);

        RuleFor(x => x.Allocations)
            .NotEmpty().WithMessage("Allocate the collection to at least one sales invoice.")
            .Must(allocations => allocations.Count <= 100)
            .WithMessage("A collection can be allocated across at most 100 invoices.");

        RuleFor(x => x.Allocations)
            .Must(allocations => allocations
                .Where(allocation => allocation.SalesInvoiceId != Guid.Empty)
                .GroupBy(allocation => allocation.SalesInvoiceId)
                .All(group => group.Count() == 1))
            .WithMessage("Each sales invoice can only be allocated once in a collection.")
            .When(x => x.Allocations.Count > 0);

        RuleForEach(x => x.Allocations).ChildRules(allocation =>
        {
            allocation.RuleFor(a => a.SalesInvoiceId)
                .NotEmpty().WithMessage("Choose a sales invoice to allocate this collection to.");
            allocation.RuleFor(a => a.Amount)
                .GreaterThan(0m).WithMessage("Allocation amount must be greater than zero.")
                .LessThanOrEqualTo(1_000_000_000m);
        });

        RuleFor(x => x.Amount)
            .Must((request, amount) =>
                decimal.Round(request.Allocations.Sum(a => a.Amount), 2, MidpointRounding.AwayFromZero) ==
                decimal.Round(amount, 2, MidpointRounding.AwayFromZero))
            .WithMessage("Allocation total must equal the collection amount.")
            .When(x => x.Allocations.Count > 0);
    }
}
