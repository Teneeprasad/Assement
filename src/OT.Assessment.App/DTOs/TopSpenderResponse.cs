
namespace OT.Assessment.App.DTOs;

public sealed record TopSpenderResponse(
    Guid AccountId,
    string Username,
    decimal TotalAmountSpend);
