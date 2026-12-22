using UnityEngine;

namespace Celestial
{
    // Schedule the entire gesture natively. Frame rate must not set the gap between impacts.
    internal sealed class TouchMotor
    {
        public void Play(TouchPattern pattern)
        {
#if UNITY_IOS && !UNITY_EDITOR
            CelestialImpact(pattern.First,pattern.Second,pattern.Third,pattern.Spacing);
#elif UNITY_ANDROID && !UNITY_EDITOR
            PlayAndroid(pattern);
#endif
        }

        public void Stop()
        {
#if UNITY_IOS && !UNITY_EDITOR
            CelestialStopImpacts();
#elif UNITY_ANDROID && !UNITY_EDITOR
            StopAndroid();
#endif
        }

#if UNITY_IOS
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void CelestialImpact(int first,int second,int third,int spacing);
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void CelestialStopImpacts();
#elif UNITY_ANDROID
        bool vibrating;
        volatile int revision;

        static AndroidJavaObject Activity()
        {
            using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return player.GetStatic<AndroidJavaObject>("currentActivity");
        }

        void StopAndroid()
        {
            revision++;
            if (!vibrating) return;
            vibrating=false;
            try
            {
                using var activity=Activity();
                using var motor=activity?.Call<AndroidJavaObject>("getSystemService","vibrator");
                motor?.Call("cancel");
            }
            catch (AndroidJavaException) { }
        }

        void PlayAndroid(TouchPattern p)
        {
            try
            {
                using var activity=Activity();
                if (activity==null) return;
                using var settings=new AndroidJavaClass("android.provider.Settings$System");
                using var resolver=activity.Call<AndroidJavaObject>("getContentResolver");
                if (settings.CallStatic<int>("getInt",resolver,"haptic_feedback_enabled",1)==0) return;
                using var motor=activity.Call<AndroidJavaObject>("getSystemService","vibrator");
                if (motor==null || !motor.Call<bool>("hasVibrator")) return;
                using var version=new AndroidJavaClass("android.os.Build$VERSION");
                int sdk=version.GetStatic<int>("SDK_INT");
                bool variable=sdk>=26 && motor.Call<bool>("hasAmplitudeControl");
                if (!variable && p.Count==1)
                {
                    // Fixed-strength motors turn even tiny amplitude requests into full-power buzzes.
                    SystemTap(activity,p.First);
                    return;
                }

                int duration=variable ? p.Duration : Mathf.Min(18,p.Duration);
                long[] times=new long[p.Count*2];
                for (int i=0;i<p.Count;i++)
                {
                    times[2*i]=i==0 ? 0 : p.Spacing-duration;
                    times[2*i+1]=duration;
                }
                using var builder=new AndroidJavaObject("android.media.AudioAttributes$Builder");
                using var usage=builder.Call<AndroidJavaObject>("setUsage",13); // ASSISTANCE_SONIFICATION
                using var content=builder.Call<AndroidJavaObject>("setContentType",4); // SONIFICATION
                using var attributes=builder.Call<AndroidJavaObject>("build");
                if (variable)
                {
                    int[] amplitudes=new int[times.Length];
                    amplitudes[1]=p.First;
                    if (p.Count>=2) amplitudes[3]=p.Second;
                    if (p.Count>=3) amplitudes[5]=p.Third;
                    using var effects=new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect=effects.CallStatic<AndroidJavaObject>("createWaveform",times,amplitudes,-1);
                    motor.Call("vibrate",effect,attributes);
                }
                else motor.Call("vibrate",times,-1,attributes);
                vibrating=true;
            }
            catch (AndroidJavaException)
            {
                try
                {
                    using var activity=Activity();
                    if (activity!=null) SystemTap(activity,p.First);
                }
                catch (AndroidJavaException) { }
            }
        }

        void SystemTap(AndroidJavaObject activity,int strength)
        {
            int ticket=revision;
            activity.Call("runOnUiThread",new AndroidJavaRunnable(()=>
            {
                if (ticket!=revision) return;
                try
                {
                    using var current=Activity();
                    using var window=current?.Call<AndroidJavaObject>("getWindow");
                    using var view=window?.Call<AndroidJavaObject>("getDecorView");
                    // CLOCK_TICK / KEYBOARD_TAP respect the user's system haptic preferences.
                    view?.Call<bool>("performHapticFeedback",strength<100 ? 4 : 3);
                }
                catch (AndroidJavaException) { }
            }));
        }
#endif
    }
}
