
using Microsoft.EntityFrameworkCore;
using OT.Assessment.Infrastructure.Contracts;
using OT.Assessment.Infrastructure.Data;
using OT.Assessment.Infrastructure.Entities;

namespace OT.Assessment.Consumer.Services;

public sealed class WagerMessageProcessor
{
    private readonly AssessmentDbContext _db;
    private readonly ILogger<WagerMessageProcessor> _logger;

    public WagerMessageProcessor(
        AssessmentDbContext db,
        ILogger<WagerMessageProcessor> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task ProcessAsync(
        CasinoWagerMessage message,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        var existing = await _db.CasinoWagers
            .AnyAsync(
                x => x.WagerId == message.WagerId,
                cancellationToken);

        if (existing)
        {
            _logger.LogInformation(
                "Duplicate wager ignored: {WagerId}",
                message.WagerId);

            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var player = await _db.Players
            .FirstOrDefaultAsync(
                x => x.AccountId == message.AccountId,
                cancellationToken);

        if (player == null)
        {
            player = new Player
            {
                AccountId = message.AccountId,
                Username = message.Username,
                CreatedAt = DateTime.UtcNow
            };

            _db.Players.Add(player);
        }
        else
        {
            player.Username = message.Username;
        }

        var wager = new CasinoWager
        {
            WagerId = message.WagerId,
            AccountId = message.AccountId,
            TransactionId = message.TransactionId,
            GameName = message.GameName,
            Provider = message.Provider,
            Amount = message.Amount,
            CreatedDateTime = message.CreatedDateTime,
            NumberOfBets = message.NumberOfBets,
            CreatedAt = DateTime.UtcNow
        };

        _db.CasinoWagers.Add(wager);

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Wager successfully stored: {WagerId}",
            message.WagerId);
    }
}
