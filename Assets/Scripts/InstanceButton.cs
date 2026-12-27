using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

public class InstanceButton : MonoBehaviour
{
    public static string currInstName;
    private bool hasDefaulted;
    public UIHandler uiHandler;
    public CanvasGroup ScreenFade;
    bool gameReady = false;
    // Set by the thread that starts the game. Unity's UI may only be changed in Update
    private volatile bool launchFailed;

    public void Update()
    {
        if (Application.platform != RuntimePlatform.Android)
            return;
        if (launchFailed)
        {
            launchFailed = false;
            uiHandler.KillSetter();
            ProgressBarManager.started = false;
            uiHandler.SetAndShowError("Prelaunch checks failed!");
        }
        currInstName = JNIStorage.instance.instancesDropdown.options[JNIStorage.instance.instancesDropdown.value].text;

        if (JNIStorage.apiClass.GetStatic<bool>("gameReady") && !gameReady) {
            gameReady = true;
            async Task FinishAnim()
            {
                await Task.Delay(200);
                XRGeneralSettings.Instance.Manager.DeinitializeLoader();
                // The game waits for this before it starts its own VR session
                JNIStorage.apiClass.SetStatic("lobbyClosed", true);
                // Unity keeps running behind the game, but nobody sees it. Leave the processor and the GPU to the game
                foreach (Camera lobbyCamera in Camera.allCameras)
                    lobbyCamera.enabled = false;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 5;
            }

            LeanTween.value(ScreenFade.gameObject,0, 1, 1).setOnUpdate(alpha => ScreenFade.alpha = alpha).setOnComplete(() => FinishAnim());
        }
    }

    public void SelectInstance()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        currInstName = JNIStorage.instance.instancesDropdown.options[JNIStorage.instance.instancesDropdown.value].text;
        // The field of this script was never set in the scene
        JNIStorage.instance.configHandler.SetLastSelectedInstance(JNIStorage.instance.instancesDropdown.value);
    }

    private static void CreateDefaultInstance(string name)
    {
        JNIStorage.apiClass.CallStatic<AndroidJavaObject>("createNewInstance", JNIStorage.activity, JNIStorage.instancesObj, name, true, name, "Fabric", null);
        JNIStorage.instance.uiHandler.SetAndShowError(currInstName + " is now installing.");
        JNIStorage.instance.UpdateInstances();
    }

    public void LaunchCurrentInstance()
    {
        if (InstanceActions.IsBusy()) return;
        if (JNIStorage.GetInstance(currInstName) == null)
        {
            Debug.Log("Instance is null!");
            
            CreateDefaultInstance(currInstName);
            return;
        }
        
        
        PojlibInstance instance = JNIStorage.GetInstance(currInstName);
        uiHandler.PlaySetter();
        ProgressBarManager.started = true;
        new Thread(() =>
        {
            AndroidJNI.AttachCurrentThread();
            if (!JNIStorage.apiClass.CallStatic<bool>("prelaunch", JNIStorage.activity, JNIStorage.instancesObj,
                    instance.raw))
            {
                launchFailed = true;
            }
            else
            {
                JNIStorage.apiClass.CallStatic("launchInstance", JNIStorage.activity, JNIStorage.accountObj,
                    instance.raw);
            }
        }).Start();
    }

    public void KillInstance()
    {
        JNIStorage.apiClass.CallStatic("restartLauncher", JNIStorage.activity);
    }

    public async void MirrorNativesForInstance()
    {
        PojlibInstance instance = JNIStorage.GetInstance(currInstName);
        JNIStorage.apiClass.CallStatic("mirrorNativesInFolder", JNIStorage.activity, JNIStorage.instancesObj, instance.raw, "/sdcard/Android/data/com.qcxr.qcxr/files/natives");
    }

    public async void ImportSaves()
    {
        PojlibInstance instance = JNIStorage.GetInstance(currInstName);
        JNIStorage.apiClass.CallStatic("unzipSavesFromFolder", instance.raw, "/sdcard/Android/data/com.qcxr.qcxr/files/import-saves");
    }
}