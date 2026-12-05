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
    private dynamic _databaseService;

    public TripDetailsPage(Trip trip, object databaseService)
    {
        InitializeComponent();
        _trip = trip;
        _databaseService = databaseService;
        BindingContext = _trip;
        HistoryMap.Map = new Mapsui.Map { CRS = "EPSG:3857" };
        HistoryMap.Map.Layers.Add(Mapsui.Tiling.OpenStreetMap.CreateTileLayer("BeadandoProjekt"));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is Trip trip)
        {
            await LoadRouteToMapAsync(trip.Id);
        }
    }

    private async Task LoadRouteToMapAsync(int tripId)
    {
        var widgets = HistoryMap.Map.Widgets.ToList();
        foreach (var w in widgets)
        {
            if (w.GetType().Name == "PerformanceWidget" || w.GetType().Name == "LoggingWidget")
            {
                w.Enabled = false;
            }
        }
        var points = (List<TripPoint>)await _databaseService.GetTripPointsAsync(tripId);
        if (points == null || points.Count < 2) return;
        var routeCoordinates = new List<Coordinate>();
        foreach (var p in points)
        {
            var (x, y) = Mapsui.Projections.SphericalMercator.FromLonLat(p.Longitude, p.Latitude);
            routeCoordinates.Add(new Coordinate(x, y));
        }
        var routeLayer = new MemoryLayer
        {
            Name = "SavedRouteLayer",
            Style = new VectorStyle
            {
                Line = new Pen
                {
                    Color = Mapsui.Styles.Color.FromRgba(30, 144, 255, 200),
                    Width = 6,
                    PenStrokeCap = PenStrokeCap.Round
                }
            }
        };

        var lineString = new LineString(routeCoordinates.ToArray());
        var routeFeature = new GeometryFeature(lineString);
        routeLayer.Features = new[] { routeFeature };
        HistoryMap.Map.Layers.Add(routeLayer);
        var env = lineString.EnvelopeInternal;
        var mapBox = new Mapsui.MRect(env.MinX, env.MinY, env.MaxX, env.MaxY);
        double growX = mapBox.Width > 0 ? mapBox.Width * 0.1 : 500;
        double growY = mapBox.Height > 0 ? mapBox.Height * 0.1 : 500;
        var paddedBox = mapBox.Grow(growX, growY);
        while (HistoryMap.Width <= 0 || HistoryMap.Height <= 0)
        {
            await Task.Delay(50);
        }
        MainThread.BeginInvokeOnMainThread(() =>
        {
            HistoryMap.Map.Navigator.ZoomToBox(paddedBox);
        });
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        await _databaseService.SaveTripAsync(_trip);
        await Navigation.PopModalAsync();
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void OnImageTapped(object sender, TappedEventArgs e)
    {
        if (BindingContext is Models.Trip trip && !string.IsNullOrEmpty(trip.ImagePath))
        {
            await Navigation.PushModalAsync(new FullScreenImagePage(trip.ImagePath));
        }
    }
}