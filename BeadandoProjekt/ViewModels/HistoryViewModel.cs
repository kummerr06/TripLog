using BeadandoProjekt.Models;
using BeadandoProjekt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeadandoProjekt.ViewModels
{
    public partial class HistoryViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService = new DatabaseService();

        [ObservableProperty]
        private ObservableCollection<Refueling> refuelings = new();

        [ObservableProperty]
        private ObservableCollection<Trip> trips = new();

        [RelayCommand]
        public async Task LoadHistoryAsync()
        {
            // Tankolások betöltése
            var refData = await _databaseService.GetRefuelingsAsync();
            Refuelings.Clear();
            foreach (var item in refData)
            {
                Refuelings.Add(item);
            }

            // Utazások betöltése
            var tripData = await _databaseService.GetTripsAsync();
            Trips.Clear();
            foreach (var item in tripData)
            {
                Trips.Add(item);
            }
        }

        [RelayCommand]
        public async Task DeleteRefuelingAsync(Refueling refuel)
        {
            if (refuel == null) return;
            bool confirm = await Shell.Current.DisplayAlert("Törlés", "Biztosan törlöd ezt a tankolást?", "Igen", "Mégse");
            if (confirm)
            {
                await _databaseService.DeleteRefuelingAsync(refuel);
                Refuelings.Remove(refuel);
            }
        }

        [RelayCommand]
        public async Task DeleteTripAsync(Trip trip)
        {
            if (trip == null) return;
            bool confirm = await Shell.Current.DisplayAlert("Törlés", "Biztosan törlöd ezt az utazást?", "Igen", "Mégse");
            if (confirm)
            {
                await _databaseService.DeleteTripAsync(trip);
                Trips.Remove(trip);
            }
        }
        [RelayCommand]
        public async Task SaveNoteAsync(Trip selectedTrip)
        {
            if (selectedTrip != null)
            {
                // A DatabaseService Update vagy InsertOrReplace metódusa elmenti az új megjegyzést
                await _databaseService.SaveTripAsync(selectedTrip);
                await Shell.Current.DisplayAlert("Siker", "A megjegyzés sikeresen elmentve!", "OK");
            }
        }
        [RelayCommand]
        public async Task OpenTripDetailsAsync(Trip selectedTrip)
        {
            if (selectedTrip == null) return;

            if (Application.Current?.MainPage != null)
            {
                // Létrehozzuk a felugró oldalt, és átadjuk neki az adatokat
                var detailsPage = new Views.TripDetailsPage(selectedTrip, _databaseService);

                // PushModalAsync: felugró ablakként (modálisan) nyitja meg
                await Application.Current.MainPage.Navigation.PushModalAsync(detailsPage);
            }
        }
    }
}
