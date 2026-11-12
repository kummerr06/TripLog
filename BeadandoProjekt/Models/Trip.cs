using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace BeadandoProjekt.Models
{
    public class Trip
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public double TotalDistanceKm { get; set; }
        public string? Note { get; set; }
        public double MaxSpeedKmh { get; set; }
        public double AverageSpeedKmh { get; set; }
        public string? ImagePath { get; set; }
    }
}
