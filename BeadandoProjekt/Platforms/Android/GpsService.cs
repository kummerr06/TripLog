using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;

namespace BeadandoProjekt.Platforms.Android
{
    [Service(ForegroundServiceType = ForegroundService.TypeLocation)]
    public class GpsService : Service
    {
        public override IBinder? OnBind(Intent? intent) => null;

        public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
        {
            var channelId = "GpsTrackingChannel";

            // Android 8.0 felett kötelező a Notification Channel (Értesítési csatorna)
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(channelId, "GPS Követés", NotificationImportance.Low);
                var notificationManager = (NotificationManager)GetSystemService(NotificationService)!;
                notificationManager.CreateNotificationChannel(channel);
            }

            // Az értesítés, ami látszani fog, amíg rögzíted az utat
            var notification = new NotificationCompat.Builder(this, channelId)
                .SetContentTitle("BeadandoProjekt fut")
                .SetContentText("Az útvonal rögzítése a háttérben is folyamatban van.")
                .SetSmallIcon(Microsoft.Maui.Resource.Mipmap.appicon)
                .SetOngoing(true)
                .Build();

            // Elindítjuk a Foreground Service-t, ez tartja életben az appot
            StartForeground(10001, notification, ForegroundService.TypeLocation);

            return StartCommandResult.Sticky;
        }
    }
}