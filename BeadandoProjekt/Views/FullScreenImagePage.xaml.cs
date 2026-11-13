namespace BeadandoProjekt.Views;

public partial class FullScreenImagePage : ContentPage
{
    public FullScreenImagePage(string imagePath)
    {
        InitializeComponent();

        // Betöltjük a megkapott képet
        FullImage.Source = imagePath;
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        // Visszatérés az elõzõ oldalra
        await Navigation.PopModalAsync();
    }
}