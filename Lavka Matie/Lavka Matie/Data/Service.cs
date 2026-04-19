using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Lavka_Matie.Data;

public partial class Service
{
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdService { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int DurationMinutes { get; set; }

    public bool? IsCustomization { get; set; }

    public bool? IsCosplay { get; set; }

    /// <summary>Дата создания записи; при редактировании услуги обновляется на новую дату/время.</summary>
    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public virtual ICollection<MasterService> MasterServices { get; set; } = new List<MasterService>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<ServiceCollection> ServiceCollections { get; set; } = new List<ServiceCollection>();

    public virtual ICollection<ServicePhoto> ServicePhotos { get; set; } = new List<ServicePhoto>();
}
