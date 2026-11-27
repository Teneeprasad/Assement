using Microsoft.EntityFrameworkCore;
using OT.Assessment.Infrastructure.Data;
using OT.Assessment.Infrastructure.Entities;

public async Task SaveWagerAsync(
    CasinoWagerRequest request,
    AssessmentDbContext db)
{
    var existing = await db.CasinoWagers
        .AnyAsync(x => x.WagerId == request.WagerId);

    if (existing)
        return;

    var player = await db.Players
        .FirstOrDefaultAsync(x => x.AccountId == request.AccountId);

    if (player == null)
    {
        player = new Player
        {
            AccountId = request.AccountId,
            Username = request.Username,
            CreatedAt = DateTime.UtcNow
        };

        db.Players.Add(player);
    }
    else
    {
        player.Username = request.Username;
    }

    var wager = new CasinoWager
    {
        WagerId = request.WagerId,
        AccountId = request.AccountId,
        TransactionId = request.TransactionId,
        GameName = request.GameName,
        Provider = request.Provider,
        Amount = request.Amount,
        CreatedDateTime = request.CreatedDateTime,
        NumberOfBets = request.NumberOfBets,
        CreatedAt = DateTime.UtcNow
    };

    db.CasinoWagers.Add(wager);

    await db.SaveChangesAsync();
}