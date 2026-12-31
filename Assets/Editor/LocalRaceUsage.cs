#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System.IO;

namespace CartoonRacerEditor
{
    static class LocalRaceUsage
    {
        [PostProcessBuild(100)]
        static void AddUsage(BuildTarget target, string folder)
        {
            if (target != BuildTarget.iOS) return;
            string path = Path.Combine(folder,"Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(path);
            plist.root.SetString("NSLocalNetworkUsageDescription",
                "Connect to another driver on your Wi-Fi when you host or join a local race.");
            plist.WriteToFile(path);
        }
    }
}
#endif
