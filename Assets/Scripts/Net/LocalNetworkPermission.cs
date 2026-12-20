using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace JetSkiRivals.Net
{
    /// <summary>Android 17+ (SDK 37) con target >= 37: pide ACCESS_LOCAL_NETWORK antes de abrir sockets. En el resto: no hace nada.</summary>
    public static class LocalNetworkPermission
    {
        public const string Perm = "android.permission.ACCESS_LOCAL_NETWORK";
        public static bool Denied { get; private set; }

        static bool Needed()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var v = new AndroidJavaClass("android.os.Build$VERSION");
            return v.GetStatic<int>("SDK_INT") >= 37 && TargetSdk() >= 37;
#else
            return false;
#endif
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        static int TargetSdk()
        {
            using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
            using var info = act.Call<AndroidJavaObject>("getApplicationInfo");
            return info.Get<int>("targetSdkVersion");
        }
#endif
        public static bool Granted()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return !Needed() || Permission.HasUserAuthorizedPermission(Perm);
#else
            return true;
#endif
        }

        /// <summary>Solo se llama al entrar en Multijugador LAN (nunca en Jugar solo).</summary>
        public static void Request(System.Action<bool> done)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Granted()) { done(true); return; }
            var cb = new PermissionCallbacks();
            cb.PermissionGranted += _ => { Denied = false; done(true); };
            cb.PermissionDenied += _ => { Denied = true; done(false); };
            cb.PermissionDeniedAndDontAskAgain += _ => { Denied = true; done(false); };
            Permission.RequestUserPermission(Perm, cb);
#else
            done(true);
#endif
        }

        public static void OpenSettings()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS",
                new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier));
            act.Call("startActivity", intent);
#endif
        }
    }
}
