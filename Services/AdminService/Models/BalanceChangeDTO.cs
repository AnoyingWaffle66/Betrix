using System.ComponentModel.DataAnnotations;

namespace AdminService;

public class BalanceChangeDTO
{
    [Required]
    public required string UserId { get; set; }

    [Required]
    public required int BalanceChangeAmount { get; set; }

}
