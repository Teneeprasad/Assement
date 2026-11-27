
namespace OT.Assessment.App.DTOs;

public sealed record CasinoWagerResponse(
    Guid WagerId,
    string Game,
    string Provider,
    decimal Amount,
    DateTimeOffset CreatedDate);
