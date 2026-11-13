using BeadandoProjekt.Models;
using Mapsui.Nts;
using Mapsui.Styles;
using Mapsui.Layers;
using NetTopologySuite.Geometries;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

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

        // Térkép alapbeállítása (OpenStreetMap betöltése)
        HistoryMap.Map = new Mapsui.Map { CRS = "EPSG:3857" };
        HistoryMap.Map.Layers.Add(Mapsui.Tiling.OpenStreetMap.CreateTileLayer("BeadandoProjekt"));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Ha van átadott utazás (Trip)
        if (BindingContext is Trip trip)
        {
            await LoadRouteToMapAsync(trip.Id);
        }
    }

    private async Task LoadRouteToMapAsync(int tripId)
    {
        // 1. Felesleges fejlesztõi szövegek azonnali eltüntetése (MÉG a kilépés elõtt!)
        var widgets = HistoryMap.Map.Widgets.ToList();
        foreach (var w in widgets)
        {
            if (w.GetType().Name == "PerformanceWidget" || w.GetType().Name == "LoggingWidget")
            {
                w.Enabled = false;
            }
        }

        // 2. Pontok lekérése az adatbázisból
        var points = (List<TripPoint>)await _databaseService.GetTripPointsAsync(tripId);

        // Ha kevesebb mint 2 pont van, itt kilép (de a szövegek már eltûntek)
        if (points == null || points.Count < 2) return;

        // 3. Pontok átváltása a térkép koordináta-rendszerébe
        var routeCoordinates = new List<Coordinate>();
        foreach (var p in points)
        {
            var (x, y) = Mapsui.Projections.SphericalMercator.FromLonLat(p.Longitude, p.Latitude);
            routeCoordinates.Add(new Coordinate(x, y));
        }

        // 4. A vonal (LineString) és a réteg létrehozása
        var routeLayer = new MemoryLayer
        {
            Name = "SavedRouteLayer",
            Style = new VectorStyle
            {
                Line = new Pen
                {
                    Color = Mapsui.Styles.Color.FromRgba(30, 144, 255, 200), // DodgerBlue
                    Width = 6,
                    PenStrokeCap = PenStrokeCap.Round
                }
            }
        };

        var lineString = new LineString(routeCoordinates.ToArray());
        var routeFeature = new GeometryFeature(lineString);
        routeLayer.Features = new[] { routeFeature };

        // 5. Hozzáadjuk a réteget a térképhez
        HistoryMap.Map.Layers.Add(routeLayer);

        // 6. Kamera ráigazítása a teljes útvonalra
        var env = lineString.EnvelopeInternal;
        var mapBox = new Mapsui.MRect(env.MinX, env.MinY, env.MaxX, env.MaxY);

        // Védelem a nullás méret ellen
        double growX = mapBox.Width > 0 ? mapBox.Width * 0.1 : 500;
        double growY = mapBox.Height > 0 ? mapBox.Height * 0.1 : 500;
        var paddedBox = mapBox.Grow(growX, growY);

        // BIZTOSÍTÉK: Addig várunk, amíg a térkép fizikailag meg nem jelenik
        while (HistoryMap.Width <= 0 || HistoryMap.Height <= 0)
        {
            await Task.Delay(50);
        }

        // Fõszálon való zoomolás kikényszerítése
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HistoryMap.Map.Navigator.ZoomToBox(paddedBox);
        });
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

    private async void OnImageTapped(object sender, TappedEventArgs e)
    {
        // Lekérjük az aktuális utazást a BindingContext-bõl
        if (BindingContext is Models.Trip trip && !string.IsNullOrEmpty(trip.ImagePath))
        {
            // Megnyitjuk a teljes képernyõs nézõkét, és átadjuk neki a kép útvonalát
            await Navigation.PushModalAsync(new FullScreenImagePage(trip.ImagePath));
        }
    }
}