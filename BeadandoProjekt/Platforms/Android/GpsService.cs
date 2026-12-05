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
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(channelId, "GPS Követés", NotificationImportance.Low);
                var notificationManager = (NotificationManager)GetSystemService(NotificationService)!;
                notificationManager.CreateNotificationChannel(channel);
            }
            var notification = new NotificationCompat.Builder(this, channelId)
                .SetContentTitle("BeadandoProjekt fut")
                .SetContentText("Az útvonal rögzítése a háttérben is folyamatban van.")
                .SetSmallIcon(Microsoft.Maui.Resource.Mipmap.appicon)
                .SetOngoing(true)
                .Build();
            StartForeground(10001, notification, ForegroundService.TypeLocation);

            return StartCommandResult.Sticky;
        }
    }
}