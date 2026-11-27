
using System.ComponentModel.DataAnnotations;

namespace OT.Assessment.App.DTOs;

public class CasinoWagerRequest
{
    [Required]
    public Guid WagerId { get; set; }

    public string Theme { get; set; } = string.Empty;

    [Required]
    public string Provider { get; set; } = string.Empty;

    [Required]
    public string GameName { get; set; } = string.Empty;

    [Required]
    public Guid TransactionId { get; set; }

    public Guid BrandId { get; set; }

    [Required]
    public Guid AccountId { get; set; }

    [Required]
    public string Username { get; set; } = string.Empty;

    public Guid ExternalReferenceId { get; set; }

    public Guid TransactionTypeId { get; set; }

    [Range(typeof(decimal), "0", "999999999999999")]
    public decimal Amount { get; set; }

    public DateTimeOffset CreatedDateTime { get; set; }

    [Range(0, int.MaxValue)]
    public int NumberOfBets { get; set; }

    public string CountryCode { get; set; } = string.Empty;

    public string SessionData { get; set; } = string.Empty;

    public long Duration { get; set; }
}
