using BeadandoProjekt.ViewModels;
using Mapsui.UI.Maui;
using Mapsui.Tiling;

namespace BeadandoProjekt.Views;

public partial class TripPage : ContentPage
{
    private TripViewModel? _viewModel;
    private Mapsui.UI.Maui.Pin? _myLocationPin;

    public TripPage()
    {
        InitializeComponent();

        if (RouteMap.Map != null)
        {
            RouteMap.Map.Widgets.Clear();
            var tileLayer = OpenStreetMap.CreateTileLayer("BeadandoProjektGpsApp/1.0");
            RouteMap.Map.Layers.Add(tileLayer);
        }

    }
    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is TripViewModel vm)
        {
            _viewModel = vm;
            // Feliratkozunk a helyzet frissülésére
            _viewModel.LocationUpdated += OnLocationUpdated;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_viewModel != null)
        {
            // Leiratkozunk, ha elhagyjuk az oldalt
            _viewModel.LocationUpdated -= OnLocationUpdated;
        }
    }

    private void OnLocationUpdated(object? sender, Location location)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                // 1. A Mapsui által várt MAUI Position objektum a gombostûhöz
                var pinPosition = new Mapsui.UI.Maui.Position(location.Latitude, location.Longitude);

                // 2. Ha még nincs kék pötty, létrehozzuk
                if (_myLocationPin == null)
                {
                    _myLocationPin = new Mapsui.UI.Maui.Pin(RouteMap)
                    {
                        Label = "Itt vagyok",
                        Color = Microsoft.Maui.Graphics.Colors.Blue,
                        Position = pinPosition
                    };
                    RouteMap.Pins.Add(_myLocationPin);
                }
                else
                {
                    // Ha már van pötty, csak frissítjük a helyzetét az új GPS adatra
                    _myLocationPin.Position = pinPosition;
                }

                // 3. A kamera (Navigator) követi a pozíciót (SphericalMercator konverzióval)
                var (x, y) = Mapsui.Projections.SphericalMercator.FromLonLat(location.Longitude, location.Latitude);
                RouteMap.Map?.Navigator.FlyTo(new Mapsui.MPoint(x, y), 2);
            }
            catch (Exception)
            {
                // Hibák elnyelése
            }
        });
    }
}