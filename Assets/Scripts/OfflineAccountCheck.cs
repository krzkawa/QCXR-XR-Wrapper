using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Checks on a headset that nobody wears that offline accounts are locked. Only in the separate test app, and only
// if there is a file named "offline-check" in the app's files folder. It uses the same buttons as a player, can't
// unlock anything, and writes offline-check.txt and pictures next to that file. With an official account it only
// checks the window and the keyboard, and doesn't create an account.
public class OfflineAccountCheck : MonoBehaviour
{
    private const string TestName = "CheckName";

    private static string Folder => Application.persistentDataPath + "/";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Begin()
    {
        if (Application.platform != RuntimePlatform.Android || !LoginHandler.IsTestApp) return;
        if (!File.Exists(Folder + "offline-check")) return;
        File.Delete(Folder + "offline-check");
        File.WriteAllText(Folder + "offline-check.txt", "started\n");
        new GameObject("OfflineAccountCheck").AddComponent<OfflineAccountCheck>();
    }

    private static void Log(string line)
    {
        Debug.Log("OfflineAccountCheck: " + line);
        File.AppendAllText(Folder + "offline-check.txt", line + "\n");
    }

    private static void Expect(bool passed, string what)
    {
        Log((passed ? "PASS " : "FAIL ") + what);
    }

    private IEnumerator Start()
    {
        Application.logMessageReceived += LogError;
        // Time for the launcher to load and to sign in to the saved account
        yield return new WaitForSecondsRealtime(20);

        KeyboardHandler keyboard = FindObjectOfType<KeyboardHandler>();
        LoginHandler login = keyboard.GetComponent<LoginHandler>();
        UIHandler ui = login.UIHandler;
        TMP_Dropdown list = FindObjectsOfType<TMP_Dropdown>(true)
            .First(dropdown => dropdown.options.Any(option => option.text == "Add Offline Account"));
        string before = list.captionText.text;
        Log("entries in the account list: " + list.options.Count);
        Log("demo account selected: " + login.isDemoMode);

        bool official = JNIStorage.apiClass.CallStatic<bool>("hasOfficialAccount", JNIStorage.activity);
        Log("official account added: " + official);
        if (!official)
        {
            // The same as picking the entry in the list
            ui.errorMenu.SetActive(false);
            list.value = list.options.FindIndex(option => option.text == "Add Offline Account");
            yield return null;
            yield return null;
            Expect(ui.errorMenu.activeInHierarchy, "a message is shown");
            Log("message: " + ui.errorMenu.GetComponentInChildren<TextMeshProUGUI>(true).text);
            Expect(GameObject.Find("OfflineAccountMenu") == null, "the name window stays closed");
            Expect(list.captionText.text == before, "the list goes back to the account before");
            Expect(ui.playButton.interactable == (before != "Add Account"), "Play is as before");
            yield return Picture(ui.errorMenu.transform, "offline-check-locked.png");
            ui.errorMenu.SetActive(false);
        }

        // Past the lock in the list, Pojlib has to refuse too. This also shows how the window looks.
        OfflineAccountWindow window = OfflineAccountWindow.Make(login.handler.logoutWindow, keyboard,
            username => official
                ? "not created, there is an official account"
                : JNIStorage.apiClass.CallStatic<string>("createOfflineAccount", JNIStorage.activity, username));
        window.Open();
        yield return null;
        TMP_InputField field = keyboard.offlineName;
        for (int i = 0; i < TestName.Length; i++)
        {
            // A player selects the field before typing, and maybe again in between
            if (i == 0 || i == 5)
            {
                field.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                yield return new WaitForSecondsRealtime(0.5f);
            }
            GameObject key = GameObject.Find(TestName[i].ToString().ToLower());
            EventSystem.current.SetSelectedGameObject(key);
            yield return null;
            yield return null;
            key.GetComponent<Button>().onClick.Invoke();
            yield return null;
        }
        keyboard.SpacePress();
        keyboard.KeyPress("x");
        keyboard.BackspacePress();
        yield return null;
        yield return null;
        Expect(field.textComponent.text.StartsWith(field.text) && field.text.Length > 0, "the name is drawn");
        Expect(string.Equals(keyboard.offlineName.text, TestName + "_", StringComparison.OrdinalIgnoreCase),
            "the keyboard writes the name: " + keyboard.offlineName.text);
        yield return Picture(window.transform, "offline-check-window.png");

        window.transform.Find("Popout/Create").GetComponent<Button>().onClick.Invoke();
        yield return null;
        string answer = window.transform.Find("Popout/Text (TMP)").GetComponent<TMP_Text>().text;
        Expect(window.gameObject.activeSelf && answer.Contains("official"), "no account is created: " + answer);
        yield return Picture(window.transform, "offline-check-refused.png");

        window.transform.Find("Popout/Back").GetComponent<Button>().onClick.Invoke();
        Expect(!window.gameObject.activeSelf, "the X closes the window");
        Destroy(window.gameObject);

        using (AndroidJavaObject files = JNIStorage.activity.Call<AndroidJavaObject>("getFilesDir"))
        {
            string[] saved = Directory.GetFiles(files.Call<string>("getAbsolutePath") + "/accounts", "*.json");
            Expect(saved.All(file => !File.ReadAllText(file).Contains(TestName, StringComparison.OrdinalIgnoreCase)),
                "no offline account was saved, account files: " + saved.Length);
        }
        Log("finished");
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= LogError;
    }

    private static void LogError(string message, string trace, LogType type)
    {
        if (type != LogType.Exception) return;
        File.AppendAllText(Folder + "offline-check.txt", "EXCEPTION " + message + "\n" + trace + "\n");
    }

    // Draws the part of the launcher around a window with a camera of its own, so the headset's view doesn't matter
    private static IEnumerator Picture(Transform window, string fileName)
    {
        yield return new WaitForSecondsRealtime(1);
        Transform canvas = window.GetComponentInParent<Canvas>().rootCanvas.transform;
        Rect area = ((RectTransform)canvas).rect;
        float scale = canvas.lossyScale.y;

        Camera camera = new GameObject("OfflineAccountCheckCamera").AddComponent<Camera>();
        camera.enabled = false;
        camera.stereoTargetEye = StereoTargetEyeMask.None;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.gray;
        camera.orthographic = true;
        // Some space around it, for the keyboard
        camera.orthographicSize = area.height * scale * 0.8f;
        camera.transform.rotation = canvas.rotation;
        camera.transform.position = canvas.TransformPoint(area.center) - canvas.forward * 0.5f;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 2;

        RenderTexture target = new RenderTexture(1600, 1000, 24);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = previous;
        File.WriteAllBytes(Folder + fileName, picture.EncodeToPNG());

        Destroy(camera.gameObject);
        Destroy(target);
        Destroy(picture);
    }
}
