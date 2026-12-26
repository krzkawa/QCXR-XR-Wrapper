using System.Collections;
using UnityEngine;

// Starts a game without anyone in the headset, to test versions over a cable. Only in the separate test app:
//   adb shell am start -n <package>/pojlib.UnityPlayerActivity --es launchVersion 26.4.1 --es openWorld <world folder>
// It installs the version first if needed. The world is optional.
public class TestLaunch : MonoBehaviour
{
    private string version;
    private string world;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Begin()
    {
        if (Application.platform != RuntimePlatform.Android || !LoginHandler.IsTestApp) return;

        using AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using AndroidJavaObject intent = activity.Call<AndroidJavaObject>("getIntent");
        string version = intent.Call<string>("getStringExtra", "launchVersion");
        if (string.IsNullOrEmpty(version)) return;

        TestLaunch launch = new GameObject("TestLaunch").AddComponent<TestLaunch>();
        launch.version = version;
        launch.world = intent.Call<string>("getStringExtra", "openWorld");
    }

    private static void Log(string line)
    {
        Debug.Log("TestLaunch: " + line);
    }

    private IEnumerator Start()
    {
        Log("waiting for the account");
        while (JNIStorage.instance == null || JNIStorage.accountObj == null)
            yield return new WaitForSecondsRealtime(1);

        int index = JNIStorage.instance.supportedVersions.IndexOf(version);
        if (index < 0)
        {
            Log("FAILED, " + version + " isn't in the list: " + string.Join(", ", JNIStorage.instance.supportedVersions));
            yield break;
        }
        // The same as picking the version in the list
        JNIStorage.instance.uiHandler.dropdownMain.value = index;
        JNIStorage.instance.instancesDropdown.value = index;
        InstanceButton button = FindObjectOfType<InstanceButton>(true);
        // InstanceButton reads the list every frame
        yield return null;
        yield return null;

        if (JNIStorage.GetInstance(version) == null)
        {
            Log("installing " + version);
            button.LaunchCurrentInstance();
            // Between two files the downloads count as completed for a moment
            int quietSeconds = 0;
            while (quietSeconds < 15)
            {
                yield return new WaitForSecondsRealtime(1);
                PojlibInstance instance = JNIStorage.GetInstance(version);
                bool installed = instance != null && instance.raw.Get<string[]>("knownMods") != null
                                 && JNIStorage.apiClass.CallStatic<bool>("isDownloadsCompleted");
                quietSeconds = installed ? quietSeconds + 1 : 0;
            }
        }

        JNIStorage.apiClass.SetStatic("quickPlayWorld", string.IsNullOrEmpty(world) ? null : world);
        Log("starting " + InstanceButton.currInstName + ", world: " + world);
        button.LaunchCurrentInstance();
    }
}
