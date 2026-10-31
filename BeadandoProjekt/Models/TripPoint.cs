using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace BeadandoProjekt.Models
{
    public class TripPoint
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed] // Ezzel gyorsabban tudjuk lekérdezni, melyik úthoz tartozik
        public int TripId { get; set; }

        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Speed { get; set; } // km/h-ban fogjuk elmenteni
        public DateTime Timestamp { get; set; }
    }
}
