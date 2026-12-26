using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Draws the new pages into PNG files, without a headset. Don't merge.
// Unity -batchmode -quit -projectPath . -executeMethod FeaturePreview.Render
public static class FeaturePreview
{
    private static Canvas canvas;

    public static void Render()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        WindowHandler windows = Object.FindObjectOfType<WindowHandler>(true);
        InstanceManager manager = Object.FindObjectOfType<InstanceManager>(true);
        canvas = windows.mainPanel.GetComponentInParent<Canvas>(true);

        windows.mainPanel.SetActive(false);
        windows.instanceMenu.SetActive(true);
        windows.instanceMainpage.SetActive(false);
        windows.instanceInfo.SetActive(true);

        SerializedObject fields = new SerializedObject(manager);
        T Field<T>(string name) where T : Object => (T)fields.FindProperty(name).objectReferenceValue;
        TextMeshProUGUI title = Field<TextMeshProUGUI>("instanceTitle");
        title.text = "1.21.11 copy";
        Field<TextMeshProUGUI>("instanceVersion").text = "1.21.11 - Fabric";
        Save("before");

        InstanceActions actions = InstanceActions.Make(windows.instanceInfo, title.transform.parent, windows);
        Transform list = Field<GameObject>("modArray").transform;
        for (int i = list.childCount - 1; i >= 0; i--) Object.DestroyImmediate(list.GetChild(i).gameObject);
        string[] names = { "Entity Culling", "Fabric API", "Simple Voice Chat with a very long name that has to end somewhere", "Sodium" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject row = (GameObject)Object.Instantiate(Field<GameObject>("modPrefab"), list);
            RectTransform area = row.GetComponent<RectTransform>();
            area.sizeDelta = new Vector2(675, area.sizeDelta.y);
            row.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = names[i];
            row.transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = "Using async path-tracing to hide Block-/Entities that are not visible, and some more text.";
            actions.AddToggle(row, names[i], i != 2);
        }
        // A button that shows its back to the player can't be clicked
        foreach (UnityEngine.UI.Button button in windows.instanceInfo.GetComponentsInChildren<UnityEngine.UI.Button>())
            Debug.Log("FeaturePreview: " + button.name + (Vector3.Dot(button.transform.forward, canvas.transform.forward) > 0 ? " faces the player" : " IS TURNED AWAY"));
        Save("instance");

        JNIText(windows, "Updated: jade, modmenu, waystones, xaeros-minimap, appleskin and 4 more. Also needed and installed: fabric-api, balm. Failed: litematica.");
        Save("message");
        windows.errorWindow.SetActive(false);

        BackupWindow backups = BackupWindow.Make(windows.logoutWindow);
        backups.Open(new AndroidJavaObject[0], null);
        Save("backups-empty");
        List<GameObject> rows = (List<GameObject>)typeof(BackupWindow).GetField("rows", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(backups);
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].SetActive(true);
            rows[i].GetComponentInChildren<TMP_Text>(true).text = "2" + i + " Dec 21:13   " + (120 + i) + " MB   " + (i == 1 ? "A world with a very long name that somebody typed for fun, really" : "New World");
        }
        foreach (string name in new[] { "Previous", "Next" }) backups.transform.Find("Popout/" + name).gameObject.SetActive(true);
        backups.transform.Find("Popout/Text (TMP)").GetComponent<TMP_Text>().text = "Pick a backup. It becomes a new world, and your current one stays.";
        Save("backups");
    }

    private static void JNIText(WindowHandler windows, string message)
    {
        windows.errorWindow.GetComponentInChildren<TextMeshProUGUI>(true).text = message;
        windows.errorWindow.SetActive(true);
    }

    private static void Save(string name)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform area = (RectTransform)canvas.transform;
        Vector3[] corners = new Vector3[4];
        area.GetWorldCorners(corners);
        Camera camera = new GameObject("Preview").AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = (corners[1] - corners[0]).magnitude / 2;
        camera.transform.SetPositionAndRotation((corners[0] + corners[2]) / 2 - area.forward * 0.2f, area.rotation);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = 0.5f;
        RenderTexture target = new RenderTexture(1200, 600, 24);
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        Texture2D picture = new Texture2D(1200, 600, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 1200, 600), 0, 0);
        Directory.CreateDirectory("Preview");
        File.WriteAllBytes("Preview/" + name + ".png", picture.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Debug.Log("FeaturePreview: " + name);
    }
}
