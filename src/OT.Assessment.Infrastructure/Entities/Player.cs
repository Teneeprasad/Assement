using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace OT.Assessment.Infrastructure.Entities;

public class Player
{
    public Guid AccountId { get; set; }

    public string Username { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<CasinoWager> Wagers { get; set; }
        = new List<CasinoWager>();
}

