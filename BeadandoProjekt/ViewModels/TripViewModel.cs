using BeadandoProjekt.Models;
using BeadandoProjekt.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Maps;
using System;
using System.Collections.Generic;
using System.Threading;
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

        // Ezt a kettőt fogjuk most használni
        [ObservableProperty]
        private double maxSpeed;

        [ObservableProperty]
        private double avgSpeed;

        private bool isTracking = false;
        private CancellationTokenSource? _cts;
        private Trip? _currentTrip;
        private Location? _lastLocation;

        public event EventHandler<Location>? LocationUpdated;

        [RelayCommand]
        public async Task ToggleTripAsync()
        {
            if (!isTracking)
            {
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

                // Változók nullázása új utazásnál
                Distance = 0.0;
                CurrentSpeed = "0";
                MaxSpeed = 0;
                AvgSpeed = 0;

                _currentTrip = new Trip
                {
                    StartTime = DateTime.Now,
                    TotalDistanceKm = 0
                };
                await _databaseService.SaveTripAsync(_currentTrip);

                _cts = new CancellationTokenSource();
                _lastLocation = null;

                Task.Run(async () => await TrackGpsAsync(_cts.Token));
                #if ANDROID
                var intent = new Android.Content.Intent(Android.App.Application.Context, typeof(Platforms.Android.GpsService));
                Android.App.Application.Context.StartForegroundService(intent);
                #endif
            }
            else
            {
                isTracking = false;
                ButtonText = "Utazás Indítása";
                ButtonColor = Colors.ForestGreen;

                _cts?.Cancel();
                #if ANDROID
                var stopIntent = new Android.Content.Intent(Android.App.Application.Context, typeof(Platforms.Android.GpsService));
                Android.App.Application.Context.StopService(stopIntent);
                #endif

                if (_currentTrip != null)
                {
                    _currentTrip.EndTime = DateTime.Now;
                    _currentTrip.TotalDistanceKm = Distance;
                    _currentTrip.MaxSpeedKmh = MaxSpeed;
                    _currentTrip.AverageSpeedKmh = AvgSpeed;

                    // --- ÚJ RÉSZ: Kép csatolása ---
                    string action = await Shell.Current.DisplayActionSheet("Szeretnél képet csatolni az utazáshoz?", "Kihagyás", null, "Fényképezés", "Galéria");

                    try
                    {
                        FileResult? photo = null;

                        if (action == "Fényképezés")
                        {
                            if (MediaPicker.Default.IsCaptureSupported)
                            {
                                photo = await MediaPicker.Default.CapturePhotoAsync();
                            }
                            else
                            {
                                await Shell.Current.DisplayAlert("Hiba", "A kamera nem támogatott ezen az eszközön.", "OK");
                            }
                        }
                        else if (action == "Galéria")
                        {
                            photo = await MediaPicker.Default.PickPhotoAsync();
                        }

                        // Ha választott/készített képet, elmentjük
                        if (photo != null)
                        {
                            _currentTrip.ImagePath = await SaveImageAsync(photo);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Ha a felhasználó pl. nem ad engedélyt a kamerához
                        await Shell.Current.DisplayAlert("Hiba", $"Nem sikerült a kép csatolása: {ex.Message}", "OK");
                    }
                    // --- ÚJ RÉSZ VÉGE ---

                    await _databaseService.SaveTripAsync(_currentTrip);
                }

                await Shell.Current.DisplayAlert("Siker", $"Az utazás véget ért! Megtett út: {Distance:F2} km", "OK");
            }
        }

        private async Task TrackGpsAsync(CancellationToken cancellationToken)
        {
            var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(2));

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var location = await Geolocation.GetLocationAsync(request, cancellationToken);
                    if (location != null)
                    {
                        if (location.Accuracy.HasValue && location.Accuracy.Value > 20)
                        {
                            await Task.Delay(2000, cancellationToken);
                            continue;
                        }

                        LocationUpdated?.Invoke(this, location);

                        // 1. Sebesség számítás és Maximum keresés
                        double speedKmh = location.Speed.HasValue ? location.Speed.Value * 3.6 : 0;
                        if (speedKmh < 0) speedKmh = 0;
                        CurrentSpeed = speedKmh.ToString("F0");

                        if (speedKmh > MaxSpeed)
                        {
                            MaxSpeed = speedKmh;
                        }

                        // 2. Távolság számítás
                        if (_lastLocation != null)
                        {
                            double distanceInMeters = _lastLocation.CalculateDistance(location, DistanceUnits.Kilometers) * 1000;

                            if (distanceInMeters > 5)
                            {
                                Distance += (distanceInMeters / 1000.0);
                                _lastLocation = location;

                                // 3. Átlagsebesség folyamatos frissítése (v = s / t)
                                if (_currentTrip != null && Distance > 0)
                                {
                                    double elapsedHours = (DateTime.Now - _currentTrip.StartTime).TotalHours;
                                    if (elapsedHours > 0)
                                    {
                                        AvgSpeed = Distance / elapsedHours;
                                    }
                                }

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

                await Task.Delay(2000, cancellationToken);
            }
        }
        private async Task<string> SaveImageAsync(FileResult photo)
        {
            // Generálunk egy egyedi fájlnevet, hogy ne írják felül egymást a képek
            var fileName = $"{Guid.NewGuid()}_{photo.FileName}";
            var newFile = Path.Combine(FileSystem.AppDataDirectory, fileName);

            using var stream = await photo.OpenReadAsync();
            using var newStream = File.OpenWrite(newFile);
            await stream.CopyToAsync(newStream);

            return newFile;
        }
    }
}