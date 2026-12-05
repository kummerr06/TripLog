using BeadandoProjekt.Models;
using System.Collections.ObjectModel;

namespace BeadandoProjekt.Views;

public partial class HistoryPage : ContentPage
{
    private readonly Services.DatabaseService _dbService = new();

    // Az összes utazás, amit az adatbázisból betöltünk
    private List<Trip> _allTrips = new();

    // Az összes tankolás és az év/hónap szûrõ állapotai
    private List<Refueling> _allRefuels = new();
    private List<int> _availableRefuelYears = new();
    private bool _isUpdatingRefuelPickers;

    private static readonly string[] RefuelMonthOptions =
    {
        "Egész év",
        "Január", "Február", "Március", "Április",
        "Május", "Június", "Július", "Augusztus",
        "Szeptember", "Október", "November", "December"
    };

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

        // A tankolásokat és a szûrõválasztókat is frissítjük (a Pop-up összesítõhöz is kell)
        await ReloadRefuelsAsync();
    }

    // --- Szûrõ logika (Utazások) ---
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

    // --- Szûrõgombok színének frissítése ---
    private void SetActiveChip(Button? activeBtn)
    {
        var defaultColor = Color.FromArgb("#3A3A3A");

        BtnFilterAll.BackgroundColor = defaultColor;
        BtnFilterWeek.BackgroundColor = defaultColor;
        BtnFilterLong.BackgroundColor = defaultColor;
        BtnFilterPhoto.BackgroundColor = defaultColor;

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
    private void OnTripsTabClicked(object sender, EventArgs e)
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

        await ReloadRefuelsAsync();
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
                await ReloadRefuelsAsync();
            }
        }
    }

    // --- 5. Nyugta csatolása és megtekintése ---
    private async void OnReceiptSwipeInvoked(object? sender, EventArgs e)
    {
        if (sender is SwipeItem swipeItem && swipeItem.CommandParameter is Refueling refueling)
        {
            await HandleReceiptActionAsync(refueling);
        }
    }

    private async void OnRefuelTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is Refueling refueling)
        {
            await HandleReceiptActionAsync(refueling);
        }
    }

    private async Task HandleReceiptActionAsync(Refueling refueling)
    {
        if (!refueling.HasReceipt)
        {
            string action = await DisplayActionSheet("Nyugta csatolása", "Mégse", null, "Fotó készítése", "Kép a galériából");
            await PickAndSaveReceiptAsync(refueling, action);
        }
        else
        {
            string action = await DisplayActionSheet("Nyugta kezelése", "Mégse", "Nyugta törlése", "Nyugta megtekintése", "Új fotó készítése", "Új kép a galériából");

            if (action == "Nyugta megtekintése")
            {
                await ShowReceiptPreviewAsync(refueling.ReceiptImagePath!);
            }
            else if (action == "Nyugta törlése")
            {
                refueling.ReceiptImagePath = null;
                await _dbService.UpdateRefuelingAsync(refueling);
                await ReloadRefuelsAsync();
            }
            else
            {
                await PickAndSaveReceiptAsync(refueling, action);
            }
        }
    }

    private async Task PickAndSaveReceiptAsync(Refueling refueling, string? action)
    {
        FileResult? photo = null;

        if (action == "Fotó készítése" || action == "Új fotó készítése")
        {
            if (MediaPicker.Default.IsCaptureSupported)
                photo = await MediaPicker.Default.CapturePhotoAsync();
        }
        else if (action == "Kép a galériából" || action == "Új kép a galériából")
        {
            photo = await MediaPicker.Default.PickPhotoAsync();
        }

        if (photo == null) return;

        string fileName = $"receipt_{refueling.Id}_{DateTime.Now:yyyyMMddHHmmss}{Path.GetExtension(photo.FileName)}";
        string localPath = Path.Combine(FileSystem.AppDataDirectory, fileName);

        using Stream sourceStream = await photo.OpenReadAsync();
        using FileStream localFileStream = File.OpenWrite(localPath);
        await sourceStream.CopyToAsync(localFileStream);

        refueling.ReceiptImagePath = localPath;
        await _dbService.UpdateRefuelingAsync(refueling);
        await ReloadRefuelsAsync();
    }

    private async Task ShowReceiptPreviewAsync(string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            await DisplayAlert("Hiba", "A nyugta képfájlja nem található.", "OK");
            return;
        }

        var closeButton = new Button
        {
            Text = "Bezárás",
            BackgroundColor = Colors.DodgerBlue,
            TextColor = Colors.White,
            CornerRadius = 10,
            Margin = new Thickness(20)
        };

        var previewPage = new ContentPage
        {
            BackgroundColor = Colors.Black,
            Content = new Grid
            {
                RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) },
                Children =
                {
                    new Image { Source = ImageSource.FromFile(imagePath), Aspect = Aspect.AspectFit },
                }
            }
        };

        Grid.SetRow(closeButton, 1);
        ((Grid)previewPage.Content).Children.Add(closeButton);
        closeButton.Clicked += async (_, _) => await Navigation.PopModalAsync();

        await Navigation.PushModalAsync(previewPage);
    }

    // --- 6. Tankolások betöltése, év/hónap szûrés és Pop-up statisztika ---
    private async Task ReloadRefuelsAsync()
    {
        await _dbService.Init();
        var refuels = await _dbService.GetRefuelingsAsync();
        _allRefuels = refuels.OrderByDescending(r => r.Date).ToList();

        SetupRefuelFilterPickers();
        ApplyRefuelFilter();
    }

    private void SetupRefuelFilterPickers()
    {
        _isUpdatingRefuelPickers = true;

        int previouslySelectedYear = (RefuelYearPicker.SelectedIndex >= 0 && RefuelYearPicker.SelectedIndex < _availableRefuelYears.Count)
            ? _availableRefuelYears[RefuelYearPicker.SelectedIndex]
            : DateTime.Now.Year;

        int previouslySelectedMonth = RefuelMonthPicker.SelectedIndex >= 0
            ? RefuelMonthPicker.SelectedIndex
            : 0; // 0 = Egész év

        _availableRefuelYears = _allRefuels
            .Select(r => r.Date.Year)
            .Concat(_allTrips.Select(t => t.StartTime.Year))
            .Append(DateTime.Now.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();

        RefuelYearPicker.ItemsSource = _availableRefuelYears.Select(y => y.ToString()).ToList();
        int yearIndex = _availableRefuelYears.IndexOf(previouslySelectedYear);
        RefuelYearPicker.SelectedIndex = yearIndex >= 0 ? yearIndex : 0;

        if (RefuelMonthPicker.ItemsSource == null)
        {
            RefuelMonthPicker.ItemsSource = RefuelMonthOptions.ToList();
        }
        RefuelMonthPicker.SelectedIndex = Math.Clamp(previouslySelectedMonth, 0, RefuelMonthOptions.Length - 1);

        _isUpdatingRefuelPickers = false;
    }

    private void OnRefuelFilterChanged(object? sender, EventArgs e)
    {
        if (_isUpdatingRefuelPickers) return;
        ApplyRefuelFilter();
    }

    private void ApplyRefuelFilter()
    {
        if (RefuelYearPicker.SelectedIndex < 0 || RefuelYearPicker.SelectedIndex >= _availableRefuelYears.Count)
        {
            RefuelsListView.ItemsSource = _allRefuels;
            return;
        }

        int selectedYear = _availableRefuelYears[RefuelYearPicker.SelectedIndex];
        int selectedMonth = Math.Max(0, RefuelMonthPicker.SelectedIndex); // 0 = Egész év, 1..12 = adott hónap

        var filtered = _allRefuels
            .Where(r => r.Date.Year == selectedYear && (selectedMonth == 0 || r.Date.Month == selectedMonth))
            .OrderByDescending(r => r.Date)
            .ToList();

        RefuelsListView.ItemsSource = filtered;
    }

    private async void OnOpenRefuelStatsClicked(object? sender, EventArgs e)
    {
        if (_availableRefuelYears.Count == 0)
        {
            await ReloadRefuelsAsync();
        }

        int selectedYear = (RefuelYearPicker.SelectedIndex >= 0 && RefuelYearPicker.SelectedIndex < _availableRefuelYears.Count)
            ? _availableRefuelYears[RefuelYearPicker.SelectedIndex]
            : DateTime.Now.Year;

        int selectedMonth = Math.Max(0, RefuelMonthPicker.SelectedIndex);

        var popup = new RefuelStatsPopupPage(
            _allRefuels,
            _allTrips,
            _availableRefuelYears,
            selectedYear,
            selectedMonth,
            onFilterUpdated: (newYear, newMonthIdx) =>
            {
                _isUpdatingRefuelPickers = true;
                int yIdx = _availableRefuelYears.IndexOf(newYear);
                if (yIdx >= 0) RefuelYearPicker.SelectedIndex = yIdx;
                RefuelMonthPicker.SelectedIndex = Math.Clamp(newMonthIdx, 0, RefuelMonthOptions.Length - 1);
                _isUpdatingRefuelPickers = false;

                ApplyRefuelFilter();
            });

        await Navigation.PushModalAsync(popup, animated: true);
    }
}