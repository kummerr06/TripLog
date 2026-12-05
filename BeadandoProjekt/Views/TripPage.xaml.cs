using System.Diagnostics;
using System.Reflection;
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
    private bool _isFirstLocation = true;
    private List<Coordinate> _routeCoordinates = new();
    private MemoryLayer? _routeLayer;
    private MemoryLayer? _carLayer;
    private IStyle? _carStyle;
    private PointFeature? _carFeature;

    // 60 FPS animációs és elõrejelzõ (Dead Reckoning) változók
    private IDispatcherTimer? _animTimer;
    private readonly Stopwatch _frameStopwatch = new();

    private Mapsui.MPoint? _targetGpsPoint;
    private Mapsui.MPoint? _currentRenderedPoint;

    private double _targetRotation;
    private double _currentRenderedRotation;

    private const double GpsHeadingMinSpeedMps = 15.0 / 3.6; // 15 km/h (~4,17 m/s)
    private double _currentSpeedMps;
    private double _mercatorScaleFactor = 1.0;
    private bool _isMovingByGps;
    private bool _useGpsHeading;
    private DateTime _lastGpsTime = DateTime.MinValue;

    public TripPage()
    {
        InitializeComponent();

        if (RouteMap.Map != null)
        {
            RouteMap.Map.Widgets.Clear();
            var tileLayer = OpenStreetMap.CreateTileLayer("BeadandoProjektGpsApp/1.0");
            RouteMap.Map.Layers.Add(tileLayer);
        }

        // Kikapcsoljuk az alapértelmezett kék pöttyöt, mert helyette az autó ikon lesz
        RouteMap.MyLocationEnabled = false;
        SetupAnimationTimer();
    }

    private void SetupAnimationTimer()
    {
        _animTimer = Dispatcher.CreateTimer();
        _animTimer.Interval = TimeSpan.FromMilliseconds(16); // ~60 FPS
        _animTimer.Tick += OnAnimationTick;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _isFirstLocation = true;
        _targetGpsPoint = null;
        _currentRenderedPoint = null;
        _currentSpeedMps = 0;
        _isMovingByGps = false;
        _useGpsHeading = false;
        _lastGpsTime = DateTime.MinValue;

        if (RouteMap.Map != null)
        {
            RouteMap.Map.Navigator.ZoomTo(2);
        }

        // Az autó réteg kerüljön felülre, az útvonal fölé
        SetupRouteLayer();
        SetupCarLayer();

        _routeCoordinates.Clear();
        if (_routeLayer != null)
            _routeLayer.Features = Array.Empty<Mapsui.IFeature>();

        if (_carLayer != null)
            _carLayer.Features = Array.Empty<Mapsui.IFeature>();

        // Iránytû indítása (15 km/h alatt ez forgatja az ikont)
        if (Compass.Default.IsSupported && !Compass.Default.IsMonitoring)
        {
            Compass.Default.ReadingChanged += OnCompassReadingChanged;
            Compass.Default.Start(SensorSpeed.UI);
        }

        _frameStopwatch.Restart();
        _animTimer?.Start();

        if (BindingContext is TripViewModel vm)
        {
            _viewModel = vm;
            _viewModel.LocationUpdated -= OnLocationUpdated;
            _viewModel.LocationUpdated += OnLocationUpdated;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _animTimer?.Stop();
        _frameStopwatch.Stop();

        if (Compass.Default.IsSupported && Compass.Default.IsMonitoring)
        {
            Compass.Default.Stop();
            Compass.Default.ReadingChanged -= OnCompassReadingChanged;
        }

        if (_viewModel != null)
        {
            _viewModel.LocationUpdated -= OnLocationUpdated;
        }
    }

    private void OnCompassReadingChanged(object? sender, CompassChangedEventArgs e)
    {
        // 15 km/h felett a GPS irányát használjuk, alatta végig az iránytû forgat
        if (_useGpsHeading) return;

        _targetRotation = e.Reading.HeadingMagneticNorth;
    }

    private void OnLocationUpdated(object? sender, Microsoft.Maui.Devices.Sensors.Location location)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var (x, y) = Mapsui.Projections.SphericalMercator.FromLonLat(location.Longitude, location.Latitude);
                var newPoint = new Mapsui.MPoint(x, y);
                var now = DateTime.UtcNow;

                // Szélességi körhöz igazított Mercator-lépték
                double latRad = location.Latitude * Math.PI / 180.0;
                _mercatorScaleFactor = 1.0 / Math.Max(0.2, Math.Cos(latRad));

                // Elsõ GPS pozíció: azonnali ráugrás animáció nélkül
                if (_isFirstLocation || _currentRenderedPoint == null || _targetGpsPoint == null)
                {
                    _isFirstLocation = false;
                    _lastGpsTime = now;

                    _currentRenderedPoint = new Mapsui.MPoint(newPoint.X, newPoint.Y);
                    _targetGpsPoint = new Mapsui.MPoint(newPoint.X, newPoint.Y);

                    if (location.Course.HasValue && (location.Speed ?? 0) >= GpsHeadingMinSpeedMps)
                    {
                        _currentRenderedRotation = location.Course.Value;
                        _targetRotation = location.Course.Value;
                    }

                    _routeCoordinates.Add(new Coordinate(newPoint.X, newPoint.Y));

                    _carFeature = new PointFeature(_currentRenderedPoint);
                    if (_carLayer != null)
                        _carLayer.Features = new[] { _carFeature };

                    SetCarRotation(_currentRenderedRotation);
                    RouteMap.Map?.Navigator.FlyTo(newPoint, 2);
                    RouteMap.Refresh();
                    return;
                }

                double dtSeconds = Math.Max(0.2, (now - _lastGpsTime).TotalSeconds);
                _lastGpsTime = now;

                double dx = newPoint.X - _targetGpsPoint.X;
                double dy = newPoint.Y - _targetGpsPoint.Y;
                double mercatorDist = Math.Sqrt(dx * dx + dy * dy);
                double realMeters = mercatorDist / _mercatorScaleFactor;

                // Sebesség meghatározása (hardveres szenzorból vagy megtett útból)
                double measuredSpeed = location.Speed ?? (realMeters / dtSeconds);

                // Pozíció siklásához már ~4,3 km/h (1,2 m/s) felett aktív marad az elõrejelzés
                _isMovingByGps = measuredSpeed > 1.2 || realMeters > 2.0;
                _currentSpeedMps = _isMovingByGps ? Math.Clamp(measuredSpeed, 0, 55) : 0;

                // Irányt csak 15 km/h (>= 4,17 m/s) felett vesz át a GPS
                _useGpsHeading = measuredSpeed >= GpsHeadingMinSpeedMps;

                if (_useGpsHeading)
                {
                    if (location.Course.HasValue)
                    {
                        _targetRotation = location.Course.Value;
                    }
                    else if (realMeters > 1.5)
                    {
                        double bearingRad = Math.Atan2(dx, dy);
                        _targetRotation = (bearingRad * (180.0 / Math.PI) + 360.0) % 360.0;
                    }
                }

                _targetGpsPoint = newPoint;

                // Útvonal pont mentése
                if (realMeters > 0.8)
                {
                    _routeCoordinates.Add(new Coordinate(newPoint.X, newPoint.Y));
                }
            }
            catch (Exception)
            {
                // Hibák elnyelése
            }
        });
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        double dtSeconds = _frameStopwatch.Elapsed.TotalSeconds;
        _frameStopwatch.Restart();

        if (_currentRenderedPoint == null || _targetGpsPoint == null || _carFeature == null)
            return;

        // 1. Folyamatos forgás csillapítással
        double rotFactor = 1.0 - Math.Exp(-14.0 * dtSeconds);
        _currentRenderedRotation = LerpAngle(_currentRenderedRotation, _targetRotation, rotFactor);
        SetCarRotation(_currentRenderedRotation);

        // 2. Elõrejelzés (Dead Reckoning): a célpontot is mozgatjuk a sebességvektorral a következõ GPS-jelig
        double timeSinceLastGps = (DateTime.UtcNow - _lastGpsTime).TotalSeconds;
        if (_isMovingByGps && _currentSpeedMps > 0.5 && timeSinceLastGps < 4.5)
        {
            double headingRad = _currentRenderedRotation * Math.PI / 180.0;
            double stepMercator = _currentSpeedMps * _mercatorScaleFactor * dtSeconds;

            _targetGpsPoint.X += Math.Sin(headingRad) * stepMercator;
            _targetGpsPoint.Y += Math.Cos(headingRad) * stepMercator;
        }

        // 3. Lágy rásimulás a célpontra
        double distToTarget = Math.Sqrt(
            Math.Pow(_targetGpsPoint.X - _currentRenderedPoint.X, 2) +
            Math.Pow(_targetGpsPoint.Y - _currentRenderedPoint.Y, 2));

        if (distToTarget > 150.0)
        {
            _currentRenderedPoint.X = _targetGpsPoint.X;
            _currentRenderedPoint.Y = _targetGpsPoint.Y;
        }
        else
        {
            double posFactor = 1.0 - Math.Exp(-8.0 * dtSeconds);
            _currentRenderedPoint.X += (_targetGpsPoint.X - _currentRenderedPoint.X) * posFactor;
            _currentRenderedPoint.Y += (_targetGpsPoint.Y - _currentRenderedPoint.Y) * posFactor;
        }

        _carFeature.Point.X = _currentRenderedPoint.X;
        _carFeature.Point.Y = _currentRenderedPoint.Y;

        // 4. Kék útvonal húzása folyamatosan az autó közepéig
        if (_routeCoordinates.Count >= 1 && _routeLayer != null)
        {
            var liveCoords = new List<Coordinate>(_routeCoordinates.Count + 1);
            liveCoords.AddRange(_routeCoordinates);
            liveCoords.Add(new Coordinate(_currentRenderedPoint.X, _currentRenderedPoint.Y));

            if (liveCoords.Count >= 2)
            {
                _routeLayer.Features = new[] { new GeometryFeature(new LineString(liveCoords.ToArray())) };
            }
        }

        // 5. Kamera folyamatos együttmozgása az autóval
        RouteMap.Map?.Navigator.CenterOn(_currentRenderedPoint);

        _carLayer?.DataHasChanged();
        RouteMap.Refresh();
    }

    private static double LerpAngle(double fromDeg, double toDeg, double t)
    {
        double diff = ((toDeg - fromDeg + 540.0) % 360.0) - 180.0;
        return (fromDeg + diff * t + 360.0) % 360.0;
    }

    private void SetCarRotation(double degrees)
    {
        if (_carStyle is ImageStyle imageStyle)
            imageStyle.SymbolRotation = degrees;
        else if (_carStyle is SymbolStyle symbolStyle)
            symbolStyle.SymbolRotation = degrees;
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
                    Color = Mapsui.Styles.Color.FromRgba(30, 144, 255, 200),
                    Width = 6,
                    PenStrokeCap = PenStrokeCap.Round
                }
            }
        };

        RouteMap.Map.Layers.Add(_routeLayer);
    }

    private void SetupCarLayer()
    {
        if (_carLayer != null || RouteMap.Map == null) return;

        _carStyle = CreateCarStyle();

        _carLayer = new MemoryLayer
        {
            Name = "CarLayer",
            Style = _carStyle
        };

        RouteMap.Map.Layers.Add(_carLayer);
    }

    private IStyle CreateCarStyle()
    {
        var assembly = typeof(TripPage).GetTypeInfo().Assembly;
        const string resourcePath = "BeadandoProjekt.Resources.MapIcons.car_icon.png";

        // Biztonsági tartalék: ha a kép nincs EmbeddedResource-ra állítva, kék nyilat rajzol
        if (assembly.GetManifestResourceInfo(resourcePath) == null)
        {
            return new SymbolStyle
            {
                SymbolType = SymbolType.Triangle,
                Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.FromRgba(30, 144, 255, 255)),
                Outline = new Pen(Mapsui.Styles.Color.White, 2),
                SymbolScale = 0.7,
                RotateWithMap = true,
                SymbolRotation = 0
            };
        }

        return new ImageStyle
        {
            Image = new Mapsui.Styles.Image
            {
                Source = $"embedded://{resourcePath}"
            },
            SymbolScale = 0.08,
            RotateWithMap = true,
            SymbolRotation = 0
        };
    }
}