using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using BeadandoProjekt.Models;
using BeadandoProjekt.Services;

namespace BeadandoProjekt.ViewModels
{
    public partial class HistoryViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService = new DatabaseService();

        [ObservableProperty]
        private ObservableCollection<Refueling> refuelings = new();

        [RelayCommand]
        public async Task LoadHistoryAsync()
        {
            var data = await _databaseService.GetRefuelingsAsync();
            Refuelings.Clear();
            foreach (var item in data)
            {
                Refuelings.Add(item);
            }
        }
        [RelayCommand]
        public async Task DeleteRefuelingAsync(Refueling refuel)
        {
            if (refuel == null) return;

            bool confirm = await Shell.Current.DisplayAlert("Törlés megerősítése", "Biztosan törölni szeretnéd ezt a tankolást?", "Igen", "Mégse");
            if (confirm)
            {
                await _databaseService.DeleteRefuelingAsync(refuel);
                Refuelings.Remove(refuel); // Azonnal eltávolítja a listából is
            }
        }
    }
}
