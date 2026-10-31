using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BeadandoProjekt.Models;
using BeadandoProjekt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BeadandoProjekt.ViewModels
{
    public partial class RefuelViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService = new DatabaseService();

        [ObservableProperty]
        private DateTime date = DateTime.Today; // Alapértelmezetten a mai napot mutatja a DatePicker

        [ObservableProperty]
        private string odometerInput;

        [ObservableProperty]
        private string litersInput;

        [ObservableProperty]
        private string priceHufInput;

        [ObservableProperty]
        private bool isFullTank;

        [RelayCommand]
        public async Task SaveRefuelingAsync()
        {
            // 1. Validáció: Ellenőrizzük, hogy nincs-e üres mező
            if (string.IsNullOrWhiteSpace(OdometerInput) ||
                string.IsNullOrWhiteSpace(LitersInput) ||
                string.IsNullOrWhiteSpace(PriceHufInput))
            {
                await Shell.Current.DisplayAlert("Hiba", "Kérlek, tölts ki minden mezőt!", "OK");
                return;
            }

            // 2. Szövegek konvertálása számokká
            int.TryParse(OdometerInput, out int odometer);

            // A vessző/pont cseréje miatt biztosan jó lesz a double konverzió
            double.TryParse(LitersInput.Replace('.', ','), out double liters);
            double.TryParse(PriceHufInput.Replace('.', ','), out double priceHuf);

            // 3. Modell létrehozása
            var refuel = new Refueling
            {
                Date = this.Date,
                Odometer = odometer,
                Liters = liters,
                PriceHuf = priceHuf,
                IsFullTank = this.IsFullTank
            };

            // 4. Mentés az adatbázisba
            await _databaseService.SaveRefuelingAsync(refuel);

            // 5. Űrlap törlése a sikeres mentés után
            OdometerInput = string.Empty;
            LitersInput = string.Empty;
            PriceHufInput = string.Empty;
            IsFullTank = false;
            Date = DateTime.Today;

            await Shell.Current.DisplayAlert("Siker", "A tankolás adatait sikeresen rögzítettük!", "OK");
        }
    }
}
