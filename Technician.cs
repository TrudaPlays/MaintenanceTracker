using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceTracker
{
    public class Technician
    {
        public int TechnicianId { get; set; }
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(60)]
        public string Department { get; set; } = "General";
        public List<WorkOrders> WorkOrders { get; set; } = new();
    }

}
