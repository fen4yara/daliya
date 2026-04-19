using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class Collection
{
    public int IdCollection { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<ServiceCollection> ServiceCollections { get; set; } = new List<ServiceCollection>();
}
