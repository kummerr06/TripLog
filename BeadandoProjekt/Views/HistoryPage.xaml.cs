using BeadandoProjekt.Models;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows.Input;

namespace BeadandoProjekt.Views;

public partial class HistoryPage : ContentPage
{
    private readonly Services.DatabaseService _dbService = new();
    private List<Trip> _allTrips = new();
    private TripFilterCriteria _currentTripFilter = new();
    private List<Refueling> _allRefuels = new();
    private List<int> _availableRefuelYears = new();
    private bool _isUpdatingRefuelPickers;
    private bool _isLoading;

    private static readonly string[] RefuelMonthOptions =
    {
        "Egész év",
        "Január", "Február", "Március", "Április",
        "Május", "Június", "Július", "Augusztus",
        "Szeptember", "Október", "November", "December"
    };
    public ObservableCollection<Trip> DisplayedTrips { get; set; } = new();
    public int FilteredCount => DisplayedTrips.Count;
    public double FilteredDistance => DisplayedTrips.Sum(t => t.TotalDistanceKm);
    public double FilteredAvgSpeed => DisplayedTrips.Count > 0 ? DisplayedTrips.Average(t => t.AverageSpeedKmh) : 0;
    public double FilteredMaxDistance => DisplayedTrips.Count > 0 ? DisplayedTrips.Max(t => t.TotalDistanceKm) : 0;
    public bool HasNoTrips => DisplayedTrips.Count == 0;
    public ICommand ResetTripFilterCommand { get; }

    public HistoryPage()
    {
        InitializeComponent();

        ResetTripFilterCommand = new Command(() => ApplyTripFilter(new TripFilterCriteria()));

        BindingContext = this;
        TripsListView.ItemsSource = DisplayedTrips;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAllDataAsync();
    }

    private async Task LoadAllDataAsync()
    {
        if (_isLoading) return;
        _isLoading = true;

        try
        {
            await _dbService.Init();
            var trips = await _dbService.GetTripsAsync();

            _allTrips = trips.OrderByDescending(t => t.StartTime).ToList();
            ApplyTripFilter(_currentTripFilter);

            await ReloadRefuelsAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Betöltési hiba", $"Nem sikerült betölteni az előzményeket: {ex.Message}", "OK");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void NotifyTripStatsChanged()
    {
        OnPropertyChanged(nameof(FilteredCount));
        OnPropertyChanged(nameof(FilteredDistance));
        OnPropertyChanged(nameof(FilteredAvgSpeed));
        OnPropertyChanged(nameof(FilteredMaxDistance));
        OnPropertyChanged(nameof(HasNoTrips));
    }
    private void ApplyTripFilter(TripFilterCriteria criteria)
    {
        _currentTripFilter = criteria;
        var filtered = _allTrips.Where(criteria.Matches).ToList();

        filtered = criteria.SortOrder switch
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

        NotifyTripStatsChanged();
        UpdateTripChipHighlight();
    }

    private void UpdateTripChipHighlight()
    {
        var defaultColor = Color.FromArgb("#3A3A3A");
        var activeColor = Colors.DodgerBlue;

        BtnFilterAll.BackgroundColor = defaultColor;
        BtnFilterWeek.BackgroundColor = defaultColor;
        BtnFilterLong.BackgroundColor = defaultColor;
        BtnFilterPhoto.BackgroundColor = defaultColor;
        BtnDetailedFilter.BackgroundColor = Color.FromArgb("#4CAF50");
        BtnDetailedFilter.Text = "Részletes ⚙️";

        if (_currentTripFilter.IsDefault)
        {
            BtnFilterAll.BackgroundColor = activeColor;
        }
        else if (_currentTripFilter.ActivePreset == "Week" &&
                 _currentTripFilter.MinDistanceKm <= 0 &&
                 _currentTripFilter.MinAverageSpeedKmh <= 0 &&
                 !_currentTripFilter.OnlyWithPhoto &&
                 _currentTripFilter.SortOrder == "Legújabb elöl")
        {
            BtnFilterWeek.BackgroundColor = activeColor;
        }
        else if (!_currentTripFilter.StartDate.HasValue &&
                 !_currentTripFilter.EndDate.HasValue &&
                 Math.Abs(_currentTripFilter.MinDistanceKm - 10) < 0.01 &&
                 _currentTripFilter.MinAverageSpeedKmh <= 0 &&
                 !_currentTripFilter.OnlyWithPhoto &&
                 _currentTripFilter.SortOrder == "Legújabb elöl")
        {
            BtnFilterLong.BackgroundColor = activeColor;
        }
        else if (!_currentTripFilter.StartDate.HasValue &&
                 !_currentTripFilter.EndDate.HasValue &&
                 _currentTripFilter.MinDistanceKm <= 0 &&
                 _currentTripFilter.MinAverageSpeedKmh <= 0 &&
                 _currentTripFilter.OnlyWithPhoto &&
                 _currentTripFilter.SortOrder == "Legújabb elöl")
        {
            BtnFilterPhoto.BackgroundColor = activeColor;
        }
        else
        {
            BtnDetailedFilter.BackgroundColor = activeColor;
            BtnDetailedFilter.Text = "Részletes ⚙️ ●";
        }
    }
    private void OnFilterAllClicked(object sender, EventArgs e)
    {
        ApplyTripFilter(new TripFilterCriteria());
    }

    private void OnFilterThisWeekClicked(object sender, EventArgs e)
    {
        ApplyTripFilter(new TripFilterCriteria
        {
            StartDate = DateTime.Today.AddDays(-7),
            EndDate = DateTime.Today,
            ActivePreset = "Week"
        });
    }

    private void OnFilterLongTripsClicked(object sender, EventArgs e)
    {
        ApplyTripFilter(new TripFilterCriteria
        {
            MinDistanceKm = 10
        });
    }

    private void OnFilterWithPhotoClicked(object sender, EventArgs e)
    {
        ApplyTripFilter(new TripFilterCriteria
        {
            OnlyWithPhoto = true
        });
    }

    private async void OnDetailedFilterClicked(object sender, EventArgs e)
    {
        var filterPopup = new TripFilterPopupPage(
            _allTrips,
            _currentTripFilter,
            onApply: updatedCriteria => ApplyTripFilter(updatedCriteria));

        await Navigation.PushModalAsync(filterPopup, animated: true);
    }

    private async void OnTripSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Trip selectedTrip)
        {
            await Navigation.PushModalAsync(new TripDetailsPage(selectedTrip, _dbService));
            TripsListView.SelectedItem = null;
        }
    }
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
    private async void OnTripTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is Trip selectedTrip)
        {
            await Navigation.PushModalAsync(new TripDetailsPage(selectedTrip, _dbService));
        }
    }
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

                NotifyTripStatsChanged();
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
                if (!string.IsNullOrEmpty(refueling.ReceiptImagePath) && File.Exists(refueling.ReceiptImagePath))
                {
                    try { File.Delete(refueling.ReceiptImagePath); } catch {}
                }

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
        if (string.IsNullOrEmpty(action) || action == "Mégse") return;

        try
        {
            FileResult? photo = null;

            if (action == "Fotó készítése" || action == "Új fotó készítése")
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await DisplayAlert("Nem támogatott", "Ez az eszköz nem támogatja a fényképezést.", "OK");
                    return;
                }
                photo = await MediaPicker.Default.CapturePhotoAsync();
            }
            else if (action == "Kép a galériából" || action == "Új kép a galériából")
            {
                photo = await MediaPicker.Default.PickPhotoAsync();
            }

            if (photo == null) return;

            string ext = Path.GetExtension(photo.FileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";

            string fileName = $"receipt_{refueling.Id}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
            string localPath = Path.Combine(FileSystem.AppDataDirectory, fileName);

            using Stream sourceStream = await photo.OpenReadAsync();
            using FileStream localFileStream = File.OpenWrite(localPath);
            await sourceStream.CopyToAsync(localFileStream);

            refueling.ReceiptImagePath = localPath;
            await _dbService.UpdateRefuelingAsync(refueling);
            await ReloadRefuelsAsync();
        }
        catch (PermissionException)
        {
            await DisplayAlert("Engedély szükséges", "A nyugta csatolásához engedélyezd a kamera vagy a tárhely hozzáférést.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Hiba", $"Nem sikerült menteni a nyugtát: {ex.Message}", "OK");
        }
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
            : 0;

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
        int selectedMonth = Math.Max(0, RefuelMonthPicker.SelectedIndex);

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
    private async void OnExportCsvClicked(object? sender, EventArgs e)
    {
        try
        {
            var sb = new StringBuilder();
            var hu = new CultureInfo("hu-HU");

            if (TripsContainer.IsVisible)
            {
                sb.AppendLine("Időpont;Távolság (km);Átlagsebesség (km/h)");
                foreach (var trip in DisplayedTrips)
                {
                    sb.AppendLine($"{trip.StartTime:yyyy.MM.dd HH:mm};{trip.TotalDistanceKm.ToString("F2", hu)};{trip.AverageSpeedKmh.ToString("F1", hu)}");
                }
            }
            else
            {
                sb.AppendLine("Dátum;Mennyiség (liter);Összeg (Ft);Egységár (Ft/l);Nyugta csatolva");
                var currentRefuels = RefuelsListView.ItemsSource as IEnumerable<Refueling> ?? _allRefuels;
                foreach (var r in currentRefuels)
                {
                    double unitPrice = r.Liters > 0 ? r.PriceHuf / r.Liters : 0;
                    sb.AppendLine($"{r.Date:yyyy.MM.dd};{r.Liters.ToString("F2", hu)};{r.PriceHuf};{unitPrice.ToString("F1", hu)};{(r.HasReceipt ? "Igen" : "Nem")}");
                }
            }

            string prefix = TripsContainer.IsVisible ? "utazasok" : "tankolasok";
            string filePath = Path.Combine(FileSystem.CacheDirectory, $"{prefix}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Előzmények exportálása (CSV)",
                File = new ShareFile(filePath)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Exportálási hiba", $"Nem sikerült létrehozni a CSV fájlt: {ex.Message}", "OK");
        }
    }
}