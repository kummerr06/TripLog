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
        private DateTime date = DateTime.Today;

        [ObservableProperty]
        private string odometerInput;

        [ObservableProperty]
        private string litersInput;

        [ObservableProperty]
        private string priceHufInput;

        [RelayCommand]
        public async Task SaveRefuelingAsync()
        {
            if (string.IsNullOrWhiteSpace(OdometerInput) ||
                string.IsNullOrWhiteSpace(LitersInput) ||
                string.IsNullOrWhiteSpace(PriceHufInput))
            {
                await Shell.Current.DisplayAlert("Hiba", "Kérlek, tölts ki minden mezőt!", "OK");
                return;
            }
            int.TryParse(OdometerInput, out int odometer);

            double.TryParse(LitersInput.Replace('.', ','), out double liters);
            double.TryParse(PriceHufInput.Replace('.', ','), out double priceHuf);
            var refuel = new Refueling
            {
                Date = this.Date,
                Odometer = odometer,
                Liters = liters,
                PriceHuf = priceHuf
            };
            await _databaseService.SaveRefuelingAsync(refuel);
            OdometerInput = string.Empty;
            LitersInput = string.Empty;
            PriceHufInput = string.Empty;
            Date = DateTime.Today;
            await Shell.Current.DisplayAlert("Siker", "A tankolás adatait sikeresen rögzítettük!", "OK");
        }
    }
}
