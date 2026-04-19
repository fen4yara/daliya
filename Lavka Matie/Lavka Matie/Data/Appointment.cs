using System;
using System.Collections.Generic;

namespace Lavka_Matie.Data;

public partial class Appointment
{
    public int IdAppointment { get; set; }

    public int ClientId { get; set; }

    public int MasterId { get; set; }

    public int ServiceId { get; set; }

    public DateOnly AppointmentDate { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public int QueueNumber { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? CreatedAt { get; set; }

    public virtual User Client { get; set; } = null!;

    public virtual Master Master { get; set; } = null!;

    public virtual Service Service { get; set; } = null!;
}
