using BeadandoProjekt.Models;

namespace BeadandoProjekt.Views;

public class TripFilterCriteria
{
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public double MinDistanceKm { get; set; }
    public double MinAverageSpeedKmh { get; set; }
    public bool OnlyWithPhoto { get; set; }
    public string SortOrder { get; set; } = "Legújabb elöl";
    public string ActivePreset { get; set; } = "All";

    public bool IsDefault =>
        !StartDate.HasValue &&
        !EndDate.HasValue &&
        MinDistanceKm <= 0 &&
        MinAverageSpeedKmh <= 0 &&
        !OnlyWithPhoto &&
        SortOrder == "Legújabb elöl";

    public bool Matches(Trip trip)
    {
        if (StartDate.HasValue && trip.StartTime.Date < StartDate.Value.Date)
            return false;

        if (EndDate.HasValue && trip.StartTime.Date > EndDate.Value.Date)
            return false;

        if (MinDistanceKm > 0 && trip.TotalDistanceKm < MinDistanceKm)
            return false;

        if (MinAverageSpeedKmh > 0 && trip.AverageSpeedKmh < MinAverageSpeedKmh)
            return false;

        if (OnlyWithPhoto && string.IsNullOrEmpty(trip.ImagePath))
            return false;

        return true;
    }

    public TripFilterCriteria Clone() => new()
    {
        StartDate = StartDate,
        EndDate = EndDate,
        MinDistanceKm = MinDistanceKm,
        MinAverageSpeedKmh = MinAverageSpeedKmh,
        OnlyWithPhoto = OnlyWithPhoto,
        SortOrder = SortOrder,
        ActivePreset = ActivePreset
    };
}

public partial class TripFilterPopupPage : ContentPage
{
    private readonly List<Trip> _allTrips;
    private readonly Action<TripFilterCriteria> _onApply;
    private readonly DateTime _earliestTripDate;
    private TripFilterCriteria _workingCriteria;
    private bool _isInitializing;

    private static readonly string[] SortOptions =
    {
        "Legújabb elöl",
        "Legrégebbi elöl",
        "Leghosszabb elöl",
        "Leggyorsabb elöl"
    };

    public TripFilterPopupPage(
        List<Trip> allTrips,
        TripFilterCriteria currentCriteria,
        Action<TripFilterCriteria> onApply)
    {
        InitializeComponent();

        _allTrips = allTrips;
        _onApply = onApply;
        _workingCriteria = currentCriteria.Clone();

        _earliestTripDate = _allTrips.Count > 0
            ? _allTrips.Min(t => t.StartTime).Date
            : DateTime.Today.AddYears(-1);

        SortOrderPicker.ItemsSource = SortOptions.ToList();
        LoadCriteriaIntoControls();
    }

    private void LoadCriteriaIntoControls()
    {
        _isInitializing = true;

        StartDatePicker.Date = _workingCriteria.StartDate ?? _earliestTripDate;
        EndDatePicker.Date = _workingCriteria.EndDate ?? DateTime.Today;

        MinDistanceSlider.Value = Math.Clamp(_workingCriteria.MinDistanceKm, 0, 100);
        LblMinDistanceValue.Text = $"{(int)MinDistanceSlider.Value} km";

        MinSpeedSlider.Value = Math.Clamp(_workingCriteria.MinAverageSpeedKmh, 0, 130);
        LblMinSpeedValue.Text = $"{(int)MinSpeedSlider.Value} km/h";

        OnlyPhotoSwitch.IsToggled = _workingCriteria.OnlyWithPhoto;

        int sortIdx = Array.IndexOf(SortOptions, _workingCriteria.SortOrder);
        SortOrderPicker.SelectedIndex = sortIdx >= 0 ? sortIdx : 0;

        HighlightPresetButton(_workingCriteria.ActivePreset);

        _isInitializing = false;
        UpdateLivePreview();
    }

    private void HighlightPresetButton(string preset)
    {
        var inactiveBg = Color.FromArgb("#2C2C2C");
        var activeBg = Colors.DodgerBlue;

        BtnPresetAll.BackgroundColor = preset == "All" ? activeBg : inactiveBg;
        BtnPresetAll.TextColor = preset == "All" ? Colors.White : Colors.LightGray;

        BtnPresetToday.BackgroundColor = preset == "Today" ? activeBg : inactiveBg;
        BtnPresetToday.TextColor = preset == "Today" ? Colors.White : Colors.LightGray;

        BtnPresetWeek.BackgroundColor = preset == "Week" ? activeBg : inactiveBg;
        BtnPresetWeek.TextColor = preset == "Week" ? Colors.White : Colors.LightGray;

        BtnPresetMonth.BackgroundColor = preset == "Month" ? activeBg : inactiveBg;
        BtnPresetMonth.TextColor = preset == "Month" ? Colors.White : Colors.LightGray;

        BtnPresetYear.BackgroundColor = preset == "Year" ? activeBg : inactiveBg;
        BtnPresetYear.TextColor = preset == "Year" ? Colors.White : Colors.LightGray;
    }
    private void OnPresetAllClicked(object? sender, EventArgs e)
    {
        _isInitializing = true;
        _workingCriteria.StartDate = null;
        _workingCriteria.EndDate = null;
        _workingCriteria.ActivePreset = "All";
        StartDatePicker.Date = _earliestTripDate;
        EndDatePicker.Date = DateTime.Today;
        HighlightPresetButton("All");
        _isInitializing = false;
        UpdateLivePreview();
    }

    private void OnPresetTodayClicked(object? sender, EventArgs e)
    {
        ApplyDatePreset("Today", DateTime.Today, DateTime.Today);
    }

    private void OnPresetWeekClicked(object? sender, EventArgs e)
    {
        ApplyDatePreset("Week", DateTime.Today.AddDays(-7), DateTime.Today);
    }

    private void OnPresetMonthClicked(object? sender, EventArgs e)
    {
        var firstDayOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        ApplyDatePreset("Month", firstDayOfMonth, DateTime.Today);
    }

    private void OnPresetYearClicked(object? sender, EventArgs e)
    {
        var firstDayOfYear = new DateTime(DateTime.Today.Year, 1, 1);
        ApplyDatePreset("Year", firstDayOfYear, DateTime.Today);
    }

    private void ApplyDatePreset(string presetName, DateTime start, DateTime end)
    {
        _isInitializing = true;
        _workingCriteria.StartDate = start;
        _workingCriteria.EndDate = end;
        _workingCriteria.ActivePreset = presetName;
        StartDatePicker.Date = start;
        EndDatePicker.Date = end;
        HighlightPresetButton(presetName);
        _isInitializing = false;
        UpdateLivePreview();
    }

    private void OnCustomDateSelected(object? sender, DateChangedEventArgs e)
    {
        if (_isInitializing) return;

        if (StartDatePicker.Date > EndDatePicker.Date)
        {
            _isInitializing = true;
            EndDatePicker.Date = StartDatePicker.Date;
            _isInitializing = false;
        }

        _workingCriteria.StartDate = StartDatePicker.Date;
        _workingCriteria.EndDate = EndDatePicker.Date;
        _workingCriteria.ActivePreset = "Custom";
        HighlightPresetButton("Custom");
        UpdateLivePreview();
    }

    private void OnMinDistanceChanged(object? sender, ValueChangedEventArgs e)
    {
        int snappedKm = (int)Math.Round(e.NewValue);
        LblMinDistanceValue.Text = $"{snappedKm} km";

        if (_isInitializing) return;
        _workingCriteria.MinDistanceKm = snappedKm;
        UpdateLivePreview();
    }

    private void OnMinSpeedChanged(object? sender, ValueChangedEventArgs e)
    {
        int snappedSpeed = (int)(Math.Round(e.NewValue / 5.0) * 5);
        LblMinSpeedValue.Text = $"{snappedSpeed} km/h";

        if (_isInitializing) return;
        _workingCriteria.MinAverageSpeedKmh = snappedSpeed;
        UpdateLivePreview();
    }

    private void OnFilterControlChanged(object? sender, EventArgs e)
    {
        if (_isInitializing) return;

        _workingCriteria.OnlyWithPhoto = OnlyPhotoSwitch.IsToggled;
        if (SortOrderPicker.SelectedIndex >= 0 && SortOrderPicker.SelectedIndex < SortOptions.Length)
        {
            _workingCriteria.SortOrder = SortOptions[SortOrderPicker.SelectedIndex];
        }

        UpdateLivePreview();
    }

    private void UpdateLivePreview()
    {
        var matched = _allTrips.Where(_workingCriteria.Matches).ToList();

        LblPreviewCount.Text = $"{matched.Count} db";
        LblPreviewDistance.Text = $"{matched.Sum(t => t.TotalDistanceKm):F1} km";
        LblPreviewAvgSpeed.Text = matched.Count > 0
            ? $"{matched.Average(t => t.AverageSpeedKmh):F1} km/h"
            : "-";
    }

    private void OnResetClicked(object? sender, EventArgs e)
    {
        _workingCriteria = new TripFilterCriteria();
        LoadCriteriaIntoControls();
    }

    private async void OnApplyClicked(object? sender, EventArgs e)
    {
        _onApply.Invoke(_workingCriteria.Clone());
        await Navigation.PopModalAsync(animated: true);
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync(animated: true);
    }
}