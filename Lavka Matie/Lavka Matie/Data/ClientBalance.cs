using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class ClientBalance
{
    public int UserId { get; set; }

    public decimal Balance { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
