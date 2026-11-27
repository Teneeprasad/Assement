using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;


namespace OT.Assessment.Infrastructure.Entities;

public class CasinoWager
{
    public Guid WagerId { get; set; }

    public Guid AccountId { get; set; }

    public Guid TransactionId { get; set; }

    public string GameName { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTimeOffset CreatedDateTime { get; set; }

    public int NumberOfBets { get; set; }

    public DateTime CreatedAt { get; set; }

    public Player Player { get; set; } = null!;
}

