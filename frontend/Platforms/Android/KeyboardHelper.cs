using Android.Content;
using Android.Views.InputMethods;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui.Platform;


namespace RouteMakerAppLaptop.Platforms.Android
{
    public static class KeyboardHelper
    {
        public static void HideKeyboard()
        {
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            if (activity == null) return;

            var imm = activity.GetSystemService(Context.InputMethodService) as InputMethodManager;
            var windowToken = activity.Window?.DecorView?.WindowToken;

            imm?.HideSoftInputFromWindow(windowToken, HideSoftInputFlags.None);
        }
    }
}
