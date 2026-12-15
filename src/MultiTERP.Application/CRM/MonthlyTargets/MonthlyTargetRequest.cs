namespace MultiTERP.Application.CRM;

public sealed class MonthlyTargetRequest
{
    public int Year { get; set; }
    public int Month { get; set; }
    public Guid AssignedUserId { get; set; }
    public decimal TargetAmount { get; set; }
    public string? Notes { get; set; }
}
