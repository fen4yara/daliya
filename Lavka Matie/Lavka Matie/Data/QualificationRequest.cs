using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class QualificationRequest
{
    public int IdRequest { get; set; }

    public int MasterId { get; set; }

    public int CurrentLevel { get; set; }

    public int RequestedLevel { get; set; }

    public int? ReviewedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Master Master { get; set; } = null!;

    public virtual User? ReviewedByNavigation { get; set; }
}
