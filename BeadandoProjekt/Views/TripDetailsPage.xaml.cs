using BeadandoProjekt.Models;

namespace BeadandoProjekt.Views;

public partial class TripDetailsPage : ContentPage
{
    private Trip _trip;
    private dynamic _databaseService; // Dinamikusként kezeljük, hogy elkerüljük a névtér-hibákat a másolásnál

    public TripDetailsPage(Trip trip, object databaseService)
    {
        InitializeComponent();
        _trip = trip;
        _databaseService = databaseService;

        // Az ablak adatkötése (Binding) maga a kiválasztott Trip lesz
        BindingContext = _trip;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Elmentjük az adatbázisba a módosított megjegyzéssel
        await _databaseService.SaveTripAsync(_trip);

        // Bezárjuk a felugró ablakot
        await Navigation.PopModalAsync();
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        // Mentés nélkül zárjuk be
        await Navigation.PopModalAsync();
    }
}