using BeadandoProjekt.ViewModels;
using Mapsui.UI.Maui;
using Mapsui.Tiling;
using NetTopologySuite.Geometries;
using Mapsui.Nts;
using Mapsui.Styles;
using Mapsui.Layers;

namespace BeadandoProjekt.Views;

public partial class TripPage : ContentPage
{
    private TripViewModel? _viewModel;
    private Mapsui.UI.Maui.Pin? _myLocationPin;
    private bool _isFirstLocation = true;
    private List<Coordinate> _routeCoordinates = new();
    private MemoryLayer? _routeLayer;

    public TripPage()
    {
        InitializeComponent();

        if (RouteMap.Map != null)
        {
            RouteMap.Map.Widgets.Clear();
            var tileLayer = OpenStreetMap.CreateTileLayer("BeadandoProjektGpsApp/1.0");
            RouteMap.Map.Layers.Add(tileLayer);
        }

        // 1. Mivel már MapView-t használunk, ez a tulajdonság ismét elérhetõ!
        RouteMap.MyLocationEnabled = true;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // 1. Állapotok alaphelyzetbe állítása
        _isFirstLocation = true;

        // 2. Alapértelmezett nagyítási szint beállítása
        if (RouteMap.Map != null)
        {
            RouteMap.Map.Navigator.ZoomTo(2);
        }

        // 3. Vonalrajzoló réteg nullázása és elõkészítése az új úthoz
        SetupRouteLayer();
        _routeCoordinates.Clear();
        if (_routeLayer != null)
        {
            _routeLayer.Features = Array.Empty<Mapsui.IFeature>();
        }

        // 4. Feliratkozás a GPS eseményekre
        if (BindingContext is TripViewModel vm)
        {
            _viewModel = vm;
            // Elõször leiratkozunk (hogy ne legyen duplikáció), majd feliratkozunk
            _viewModel.LocationUpdated -= OnLocationUpdated;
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

    private void OnLocationUpdated(object? sender, Microsoft.Maui.Devices.Sensors.Location location)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                // 1. A saját gombostûd (Pin) frissítése
                var pinPosition = new Mapsui.UI.Maui.Position(location.Latitude, location.Longitude);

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
                    _myLocationPin.Position = pinPosition;
                }

                // 2. Kamera intelligens csúsztatása (Nincs ki-be zoomolás)
                var (x, y) = Mapsui.Projections.SphericalMercator.FromLonLat(location.Longitude, location.Latitude);
                var currentPoint = new Mapsui.MPoint(x, y);

                if (_isFirstLocation)
                {
                    // Csak legelõször repülünk oda, hogy megtaláljon a térképen
                    RouteMap.Map?.Navigator.FlyTo(currentPoint, 2);
                    _isFirstLocation = false;
                }
                else
                {
                    // A továbbiakban csak rácsúsztatjuk a kamerát a jelenlegi nagyítási szint megtartásával (500ms animáció)
                    RouteMap.Map?.Navigator.CenterOn(currentPoint, 500);
                }
                // 1. Új koordináta hozzáadása a listához
                _routeCoordinates.Add(new Coordinate(currentPoint.X, currentPoint.Y));

                // 2. Ha már van legalább 2 pontunk (kezdõ és végpont), megrajzoljuk a vonalat
                if (_routeCoordinates.Count >= 2 && _routeLayer != null)
                {
                    var lineString = new LineString(_routeCoordinates.ToArray());
                    var routeFeature = new GeometryFeature(lineString);

                    // Kicseréljük a réteg tartalmát az új, meghosszabbított vonalra
                    _routeLayer.Features = new[] { routeFeature };
                }

                // 3. Térkép frissítése (Ez a sorod már megvan)
                RouteMap.Refresh();
            }
            catch (Exception)
            {
                // Hibák elnyelése
            }
        });
    }
    private void SetupRouteLayer()
    {
        if (_routeLayer != null || RouteMap.Map == null) return;

        _routeLayer = new MemoryLayer
        {
            Name = "RouteLayer",
            Style = new VectorStyle
            {
                Line = new Pen
                {
                    Color = Mapsui.Styles.Color.FromRgba(30, 144, 255, 200), // DodgerBlue, picit átlátszó
                    Width = 6,
                    PenStrokeCap = PenStrokeCap.Round // Kerekített törések
                }
            }
        };

        RouteMap.Map.Layers.Add(_routeLayer);
    }
}