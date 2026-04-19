using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lavka_Matie.Data;

public partial class ServiceCollection
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdSerCol { get; set; }

    public int? ServiceId { get; set; }

    public int? CollectionId { get; set; }

    public virtual Collection? Collection { get; set; }

    public virtual Service? Service { get; set; }
}
