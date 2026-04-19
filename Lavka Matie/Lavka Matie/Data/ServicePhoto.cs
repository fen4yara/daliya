using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lavka_Matie.Data;

public partial class ServicePhoto
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdSerPhoto { get; set; }

    public int ServiceId { get; set; }

    public string PhotoUrl { get; set; } = null!;

    public virtual Service Service { get; set; } = null!;
}
