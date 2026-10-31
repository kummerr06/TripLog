namespace BeadandoProjekt.Views;

public partial class HistoryPage : ContentPage
{
    public HistoryPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ViewModels.HistoryViewModel vm)
        {
            vm.LoadHistoryCommand.Execute(null);
        }
    }
}