using BeadandoProjekt.Models;
using BeadandoProjekt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Maps;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeadandoProjekt.ViewModels
{
    public partial class TripViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService = new DatabaseService();

        [ObservableProperty]
        private string currentSpeed = "0";

        [ObservableProperty]
        private double distance = 0.0;

        [ObservableProperty]
        private string buttonText = "Utazás Indítása";

        [ObservableProperty]
        private Color buttonColor = Colors.ForestGreen;

        private bool isTracking = false;
        private CancellationTokenSource? _cts;
        private Trip? _currentTrip;
        private Location? _lastLocation;

        // Esemény a térkép követéséhez
        public event EventHandler<Location>? LocationUpdated;

        [RelayCommand]
        public async Task ToggleTripAsync()
        {
            if (!isTracking)
            {
                // Helymeghatározási engedélyek ellenőrzése
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    if (status != PermissionStatus.Granted)
                    {
                        await Shell.Current.DisplayAlert("Hiba", "A helymeghatározási engedély kötelező az utazáshoz!", "OK");
                        return;
                    }
                }

                isTracking = true;
                ButtonText = "Utazás Leállítása";
                ButtonColor = Colors.Firebrick;
                Distance = 0.0;
                CurrentSpeed = "0";

                // Új utazás rögzítése az adatbázisban
                _currentTrip = new Trip
                {
                    StartTime = DateTime.Now,
                    TotalDistanceKm = 0
                };
                await _databaseService.SaveTripAsync(_currentTrip);

                // Háttérben futó GPS figyelés indítása
                _cts = new CancellationTokenSource();
                _lastLocation = null;

                Task.Run(async () => await TrackGpsAsync(_cts.Token));
            }
            else
            {
                isTracking = false;
                ButtonText = "Utazás Indítása";
                ButtonColor = Colors.ForestGreen;

                _cts?.Cancel();

                if (_currentTrip != null)
                {
                    _currentTrip.EndTime = DateTime.Now;
                    _currentTrip.TotalDistanceKm = Distance;
                    await _databaseService.SaveTripAsync(_currentTrip);
                }

                await Shell.Current.DisplayAlert("Siker", $"Az utazás véget ért! Megtett út: {Distance:F2} km", "OK");
            }
        }

        private async Task TrackGpsAsync(CancellationToken cancellationToken)
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(3));

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var location = await Geolocation.GetLocationAsync(request, cancellationToken);
                    if (location != null)
                    {
                        LocationUpdated?.Invoke(this, location);

                        // Sebesség számítás (m/s -> km/h)
                        double speedKmh = location.Speed.HasValue ? location.Speed.Value * 3.6 : 0;
                        if (speedKmh < 0) speedKmh = 0;
                        CurrentSpeed = speedKmh.ToString("F0");

                        // Távolság számítás
                        if (_lastLocation != null)
                        {
                            double delta = _lastLocation.CalculateDistance(location, DistanceUnits.Kilometers);
                            if (delta > 0.005) // Csak ha legalább 5 métert mozdult
                            {
                                Distance += delta;
                                _lastLocation = location;

                                if (_currentTrip != null)
                                {
                                    var point = new TripPoint
                                    {
                                        TripId = _currentTrip.Id,
                                        Latitude = location.Latitude,
                                        Longitude = location.Longitude,
                                        Speed = speedKmh,
                                        Timestamp = DateTime.Now
                                    };
                                    await _databaseService.SaveTripPointAsync(point);
                                }
                            }
                        }
                        else
                        {
                            _lastLocation = location;
                        }
                    }
                }
                catch (Exception)
                {
                    // Átugorjuk az esetleges átmeneti GPS hibákat
                }

                await Task.Delay(3000, cancellationToken);
            }
        }
    }
}
