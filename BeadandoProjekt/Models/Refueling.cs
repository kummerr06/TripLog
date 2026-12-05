using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace BeadandoProjekt.Models
{
    public class Refueling
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public int Odometer { get; set; }
        public double Liters { get; set; }
        public double PriceHuf { get; set; }
        public string? ReceiptImagePath { get; set; }
        [Ignore]
        public bool HasReceipt => !string.IsNullOrEmpty(ReceiptImagePath);
    }
}
