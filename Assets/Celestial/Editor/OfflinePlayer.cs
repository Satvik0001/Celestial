#if UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;

namespace Celestial.EditorTools
{
    // Only development builds need a connection to the Unity profiler.
    public sealed class OfflinePlayer : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 100;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (EditorUserBuildSettings.development) return;
            var file = Path.Combine(path,"src","main","AndroidManifest.xml");
            var manifest = XDocument.Load(file);
            XNamespace android = "http://schemas.android.com/apk/res/android";
            var network = manifest.Root.Elements("uses-permission")
                .Where(p => (string)p.Attribute(android+"name") == "android.permission.INTERNET").ToList();
            if (network.Count == 0) return;
            foreach (var permission in network) permission.Remove();
            manifest.Save(file);
        }
    }
}
#endif
