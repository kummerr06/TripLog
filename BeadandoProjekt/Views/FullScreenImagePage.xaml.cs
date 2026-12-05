namespace BeadandoProjekt.Views;

public partial class FullScreenImagePage : ContentPage
{
    public FullScreenImagePage(string imagePath)
    {
        InitializeComponent();
        FullImage.Source = imagePath;
    }

    private async void OnCloseClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }
}