using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class MasterService
{
    public int IdMasSer { get; set; }

    public int? MasterId { get; set; }

    public int? ServiceId { get; set; }

    public virtual Master? Master { get; set; }

    public virtual Service? Service { get; set; }
}
