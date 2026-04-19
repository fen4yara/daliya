using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class Transaction
{
    public int IdTransaction { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    public string Method { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
