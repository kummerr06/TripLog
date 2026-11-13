using BeadandoProjekt.Models;
using System.Collections.ObjectModel;

namespace BeadandoProjekt.Views;

public partial class HistoryPage : ContentPage
{
    private readonly Services.DatabaseService _dbService = new();

    // Az összes utazás, amit az adatbázisból betöltünk
    private List<Trip> _allTrips = new();

    // A felületen megjelenített (szûrt) utazások listája
    public ObservableCollection<Trip> DisplayedTrips { get; set; } = new();

    // Dinamikus statisztikák
    public int FilteredCount => DisplayedTrips.Count;
    public double FilteredDistance => DisplayedTrips.Sum(t => t.TotalDistanceKm);

    public HistoryPage()
    {
        InitializeComponent();
        BindingContext = this;
        TripsListView.ItemsSource = DisplayedTrips;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAllTripsAsync();
    }

    private async Task LoadAllTripsAsync()
    {
        await _dbService.Init();
        var trips = await _dbService.GetTripsAsync();

        _allTrips = trips.OrderByDescending(t => t.StartTime).ToList();
        ApplyFilter(t => true); // Alapból minden megjelenik
    }

    // --- Szûrõ logika ---
    private void ApplyFilter(Func<Trip, bool> predicate, string sortOrder = "Legújabb elöl")
    {
        var filtered = _allTrips.Where(predicate).ToList();

        // Rendezés alkalmazása
        filtered = sortOrder switch
        {
            "Legrégebbi elöl" => filtered.OrderBy(t => t.StartTime).ToList(),
            "Leghosszabb elöl" => filtered.OrderByDescending(t => t.TotalDistanceKm).ToList(),
            "Leggyorsabb elöl" => filtered.OrderByDescending(t => t.AverageSpeedKmh).ToList(),
            _ => filtered.OrderByDescending(t => t.StartTime).ToList()
        };

        DisplayedTrips.Clear();
        foreach (var trip in filtered)
        {
            DisplayedTrips.Add(trip);
        }

        OnPropertyChanged(nameof(FilteredCount));
        OnPropertyChanged(nameof(FilteredDistance));
    }

    // --- ÚJ METÓDUS: Szûrõgombok színének frissítése ---
    private void SetActiveChip(Button activeBtn)
    {
        var defaultColor = Color.FromArgb("#3A3A3A"); // A gombok alap szürke színe

        // Minden gombot visszaállítunk szürkére
        BtnFilterAll.BackgroundColor = defaultColor;
        BtnFilterWeek.BackgroundColor = defaultColor;
        BtnFilterLong.BackgroundColor = defaultColor;
        BtnFilterPhoto.BackgroundColor = defaultColor;

        // Csak a megkattintott gombot színezzük kékre
        if (activeBtn != null)
        {
            activeBtn.BackgroundColor = Colors.DodgerBlue;
        }
    }

    // --- 1. Gyorsszûrõ Gombok Eseményei ---
    private void OnFilterAllClicked(object sender, EventArgs e)
    {
        SetActiveChip(sender as Button);
        ApplyFilter(t => true);
    }

    private void OnFilterThisWeekClicked(object sender, EventArgs e)
    {
        SetActiveChip(sender as Button);
        var oneWeekAgo = DateTime.Now.AddDays(-7);
        ApplyFilter(t => t.StartTime >= oneWeekAgo);
    }

    private void OnFilterLongTripsClicked(object sender, EventArgs e)
    {
        SetActiveChip(sender as Button);
        ApplyFilter(t => t.TotalDistanceKm >= 10);
    }

    private void OnFilterWithPhotoClicked(object sender, EventArgs e)
    {
        SetActiveChip(sender as Button);
        ApplyFilter(t => !string.IsNullOrEmpty(t.ImagePath));
    }

    private async void OnDetailedFilterClicked(object sender, EventArgs e)
    {
        // Ha még nem hoztad létre a FilterPage.xaml-t, ideiglenesen kommentezd ki ezt a két sort!
        // var filterPage = new FilterPage(ApplyFilter);
        // await Navigation.PushModalAsync(filterPage);
    }

    private async void OnTripSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Trip selectedTrip)
        {
            await Navigation.PushModalAsync(new TripDetailsPage(selectedTrip, _dbService));
            TripsListView.SelectedItem = null;
        }
    }

    // --- 2. Nézetváltó Kapcsoló Eseményei ---
    private async void OnTripsTabClicked(object sender, EventArgs e)
    {
        BtnTripsTab.BackgroundColor = Colors.DodgerBlue;
        BtnTripsTab.TextColor = Colors.White;

        BtnRefuelsTab.BackgroundColor = Colors.Transparent;
        BtnRefuelsTab.TextColor = Colors.LightGray;

        TripsContainer.IsVisible = true;
        RefuelsContainer.IsVisible = false;
    }

    private async void OnRefuelsTabClicked(object sender, EventArgs e)
    {
        BtnRefuelsTab.BackgroundColor = Colors.DodgerBlue;
        BtnRefuelsTab.TextColor = Colors.White;

        BtnTripsTab.BackgroundColor = Colors.Transparent;
        BtnTripsTab.TextColor = Colors.LightGray;

        TripsContainer.IsVisible = false;
        RefuelsContainer.IsVisible = true;

        // TANKOLÁSOK BETÖLTÉSE AZ ADATBÁZISBÓL
        var refuels = await _dbService.GetRefuelingsAsync();
        RefuelsListView.ItemsSource = refuels.OrderByDescending(r => r.Date).ToList();
    }

    // --- 3. Kattintás az utazás kártyára ---
    private async void OnTripTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is Trip selectedTrip)
        {
            await Navigation.PushModalAsync(new TripDetailsPage(selectedTrip, _dbService));
        }
    }

    // --- 4. Törlés (SwipeView) Események ---
    private async void OnDeleteTripInvoked(object sender, EventArgs e)
    {
        var swipeItem = sender as SwipeItem;
        if (swipeItem?.CommandParameter is Trip tripToDelete)
        {
            bool confirm = await DisplayAlert("Törlés", "Biztosan törölni szeretnéd ezt az utazást?", "Igen", "Mégse");
            if (confirm)
            {
                await _dbService.DeleteTripAsync(tripToDelete);

                _allTrips.Remove(tripToDelete);
                DisplayedTrips.Remove(tripToDelete);

                OnPropertyChanged(nameof(FilteredCount));
                OnPropertyChanged(nameof(FilteredDistance));
            }
        }
    }

    private async void OnDeleteRefuelInvoked(object sender, EventArgs e)
    {
        var swipeItem = sender as SwipeItem;
        if (swipeItem?.CommandParameter is Refueling refuelToDelete)
        {
            bool confirm = await DisplayAlert("Törlés", "Biztosan törölni szeretnéd ezt a tankolást?", "Igen", "Mégse");
            if (confirm)
            {
                await _dbService.DeleteRefuelingAsync(refuelToDelete);

                var refuels = await _dbService.GetRefuelingsAsync();
                RefuelsListView.ItemsSource = refuels.OrderByDescending(r => r.Date).ToList();
            }
        }
    }
}