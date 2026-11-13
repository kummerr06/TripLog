using BeadandoProjekt.Models;

namespace BeadandoProjekt.Views;

public partial class FilterPage : ContentPage
{
    private Action<Func<Trip, bool>, string> _applyFilterAction;

    public FilterPage(Action<Func<Trip, bool>, string> applyFilterAction)
    {
        InitializeComponent();
        _applyFilterAction = applyFilterAction;

        // Dátumok alapbeállítása az elmúlt 1 hónapra
        StartDatePicker.Date = DateTime.Now.AddMonths(-1);
        EndDatePicker.Date = DateTime.Now;
    }

    private async void OnApplyClicked(object sender, EventArgs e)
    {
        DateTime start = StartDatePicker.Date;
        DateTime end = EndDatePicker.Date.AddDays(1).AddTicks(-1); // A nap legvége
        double minDistance = DistanceSlider.Value;
        string sortOrder = SortPicker.SelectedItem?.ToString() ?? "Legújabb elöl";

        // Visszaszólunk az Elõzmények oldalnak a kész szûrési logikával
        _applyFilterAction.Invoke(trip =>
            trip.StartTime >= start &&
            trip.StartTime <= end &&
            trip.TotalDistanceKm >= minDistance,
            sortOrder);

        await Navigation.PopModalAsync();
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}