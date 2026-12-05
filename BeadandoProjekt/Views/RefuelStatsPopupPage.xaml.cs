using System.Globalization;
using BeadandoProjekt.Models;

namespace BeadandoProjekt.Views;

public partial class RefuelStatsPopupPage : ContentPage
{
    private readonly List<Refueling> _allRefuels;
    private readonly List<Trip> _allTrips;
    private readonly List<int> _availableYears;
    private readonly Action<int, int>? _onFilterUpdated;
    private bool _isInitializing;

    private static readonly string[] MonthOptions =
    {
        "Egész év",
        "Január", "Február", "Március", "Április",
        "Május", "Június", "Július", "Augusztus",
        "Szeptember", "Október", "November", "December"
    };

    public RefuelStatsPopupPage(
        List<Refueling> allRefuels,
        List<Trip> allTrips,
        List<int> availableYears,
        int selectedYear,
        int selectedMonthIndex,
        Action<int, int>? onFilterUpdated = null)
    {
        InitializeComponent();

        _allRefuels = allRefuels;
        _allTrips = allTrips;
        _availableYears = availableYears;
        _onFilterUpdated = onFilterUpdated;

        _isInitializing = true;

        PopupYearPicker.ItemsSource = _availableYears.Select(y => y.ToString()).ToList();
        int yearIdx = _availableYears.IndexOf(selectedYear);
        PopupYearPicker.SelectedIndex = yearIdx >= 0 ? yearIdx : 0;

        PopupMonthPicker.ItemsSource = MonthOptions.ToList();
        PopupMonthPicker.SelectedIndex = Math.Clamp(selectedMonthIndex, 0, MonthOptions.Length - 1);

        _isInitializing = false;

        RecalculateStats();
    }

    private void OnPopupFilterChanged(object? sender, EventArgs e)
    {
        if (_isInitializing) return;

        RecalculateStats();

        if (PopupYearPicker.SelectedIndex >= 0 && PopupYearPicker.SelectedIndex < _availableYears.Count)
        {
            int year = _availableYears[PopupYearPicker.SelectedIndex];
            int monthIdx = Math.Max(0, PopupMonthPicker.SelectedIndex);
            _onFilterUpdated?.Invoke(year, monthIdx);
        }
    }

    private void RecalculateStats()
    {
        if (PopupYearPicker.SelectedIndex < 0 || PopupYearPicker.SelectedIndex >= _availableYears.Count)
            return;

        int selectedYear = _availableYears[PopupYearPicker.SelectedIndex];
        int selectedMonth = Math.Max(0, PopupMonthPicker.SelectedIndex); // 0 = Egész év, 1..12 = Hónap

        LblPeriodSubtitle.Text = selectedMonth == 0
            ? $"{selectedYear} – Egész év"
            : $"{selectedYear}. {MonthOptions[selectedMonth].ToLower(new CultureInfo("hu-HU"))}";

        var filteredRefuels = _allRefuels
            .Where(r => r.Date.Year == selectedYear && (selectedMonth == 0 || r.Date.Month == selectedMonth))
            .ToList();

        var filteredTrips = _allTrips
            .Where(t => t.StartTime.Year == selectedYear && (selectedMonth == 0 || t.StartTime.Month == selectedMonth))
            .ToList();

        double totalLiters = filteredRefuels.Sum(r => r.Liters);
        double totalSpent = filteredRefuels.Sum(r => r.PriceHuf);
        double avgPricePerLiter = totalLiters > 0 ? totalSpent / totalLiters : 0;
        double totalKm = filteredTrips.Sum(t => t.TotalDistanceKm);

        LblTotalLiters.Text = $"{totalLiters:F2} l";
        LblTotalSpent.Text = $"{totalSpent:N0} Ft";
        LblAvgPrice.Text = totalLiters > 0 ? $"{avgPricePerLiter:F1} Ft/l" : "-";
        LblTotalKm.Text = $"{totalKm:F1} km";

        // Extra mutatók
        if (totalKm > 0 && totalLiters > 0)
        {
            double consumption = (totalLiters / totalKm) * 100.0;
            LblConsumption.Text = $"{consumption:F2} l / 100 km";
        }
        else
        {
            LblConsumption.Text = "Nincs elég adat";
        }

        if (totalKm > 0 && totalSpent > 0)
        {
            double costPerKm = totalSpent / totalKm;
            LblCostPerKm.Text = $"{costPerKm:F1} Ft / km";
        }
        else
        {
            LblCostPerKm.Text = "-";
        }

        if (filteredRefuels.Count > 0)
        {
            double avgSpendPerFill = (double)totalSpent / filteredRefuels.Count;
            LblRefuelCount.Text = $"{filteredRefuels.Count} db (átl. {avgSpendPerFill:N0} Ft)";

            var unitPrices = filteredRefuels
                .Where(r => r.Liters > 0)
                .Select(r => (double)r.PriceHuf / r.Liters)
                .ToList();

            LblMinMaxPrice.Text = unitPrices.Count > 0
                ? $"{unitPrices.Min():F1} – {unitPrices.Max():F1} Ft/l"
                : "-";
        }
        else
        {
            LblRefuelCount.Text = "0 db";
            LblMinMaxPrice.Text = "-";
        }

        // Havi bontás megjelenítése csak Egész év esetén
        BuildMonthlyBreakdown(selectedYear, selectedMonth == 0, filteredRefuels);
    }

    private void BuildMonthlyBreakdown(int year, bool isWholeYear, List<Refueling> yearRefuels)
    {
        MonthlyBreakdownContainer.Children.Clear();

        if (!isWholeYear || yearRefuels.Count == 0)
        {
            MonthlyBreakdownCard.IsVisible = false;
            return;
        }

        MonthlyBreakdownCard.IsVisible = true;

        var monthlyGroups = yearRefuels
            .GroupBy(r => r.Date.Month)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                Month = g.Key,
                Spent = g.Sum(x => x.PriceHuf),
                Liters = g.Sum(x => x.Liters)
            })
            .ToList();

        double maxMonthlySpent = Math.Max(1, monthlyGroups.Max(m => m.Spent));

        foreach (var item in monthlyGroups)
        {
            var rowGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(95)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8
            };

            var lblMonth = new Label
            {
                Text = MonthOptions[item.Month],
                TextColor = Colors.LightGray,
                FontSize = 12,
                VerticalOptions = LayoutOptions.Center
            };

            var progress = new ProgressBar
            {
                Progress = item.Spent / maxMonthlySpent,
                ProgressColor = Colors.DodgerBlue,
                BackgroundColor = Color.FromArgb("#3A3A3A"),
                VerticalOptions = LayoutOptions.Center
            };

            var lblValue = new Label
            {
                Text = $"{item.Spent:N0} Ft ({item.Liters:F1} l)",
                TextColor = Colors.White,
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.End,
                VerticalOptions = LayoutOptions.Center
            };

            Grid.SetColumn(lblMonth, 0);
            Grid.SetColumn(progress, 1);
            Grid.SetColumn(lblValue, 2);

            rowGrid.Children.Add(lblMonth);
            rowGrid.Children.Add(progress);
            rowGrid.Children.Add(lblValue);

            MonthlyBreakdownContainer.Children.Add(rowGrid);
        }
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync(animated: true);
    }
}