using Android.App;
using Android.Content;
using REKO.Classes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace REKO.Platforms.Android
{
    [BroadcastReceiver(Enabled = true, Exported = false)]
    [IntentFilter(new[] { Intent.ActionUserPresent })] // se dispara al desbloquear
    internal class ScreenReceiver : BroadcastReceiver
    {
        public override async void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.Action == Intent.ActionUserPresent)
                await FocusAutoScheduler.ReportScreenUnlockAsync(1);
        }
    }
}
