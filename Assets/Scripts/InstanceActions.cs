using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The buttons on the page of an instance: update its mods, copy it, restore a world, and turn single mods off.
// They are copies of the update button in the scene.
public class InstanceActions : MonoBehaviour
{
    private const float ToggleWidth = 80;

    private static bool working;

    private WindowHandler windowHandler;
    private GameObject updateButton;
    private BackupWindow backupWindow;
    private PojlibInstance instance;
    private Action refresh;

    public static InstanceActions Make(GameObject instancePage, Transform buttons, WindowHandler windowHandler)
    {
        InstanceActions actions = instancePage.AddComponent<InstanceActions>();
        actions.windowHandler = windowHandler;

        actions.updateButton = buttons.Find("UpdateButton").gameObject;
        UiCopy.StopTranslations(actions.updateButton);
        actions.updateButton.GetComponentInChildren<TMP_Text>(true).text = "Update Mods";
        UiCopy.SetClick(actions.updateButton, actions.UpdateMods);
        GameObject copy = UiCopy.CopyButton(actions.updateButton, buttons, "CopyButton", "Copy Instance", actions.CopyInstance);
        GameObject restore = UiCopy.CopyButton(actions.updateButton, buttons, "BackupsButton", "World Backups", actions.ShowBackups);

        // The two buttons of the scene leave space for one more above and one below them
        MoveTo(actions.updateButton, -65);
        MoveTo(copy, -108.5f);
        MoveTo(restore, -152);
        MoveTo(buttons.Find("DeleteButton").gameObject, -195.5f);
        return actions;
    }

    private static void MoveTo(GameObject button, float y)
    {
        RectTransform area = (RectTransform)button.transform;
        area.anchoredPosition = new Vector2(area.anchoredPosition.x, y);
    }

    public void Show(PojlibInstance shownInstance, Action refreshPage)
    {
        instance = shownInstance;
        refresh = refreshPage;
    }

    // Two changes at once could lose one of them, or start a game with half of its mods
    public static bool IsBusy()
    {
        if (working) Say("Please wait until the current change is done.");
        return working;
    }

    private static void Say(string message)
    {
        JNIStorage.instance.uiHandler.SetAndShowError(message);
    }

    // Runs something slow without stopping the launcher, and shows the message that it returns
    private static async Task Run(string startMessage, Func<string> work)
    {
        working = true;
        string result;
        try
        {
            Say(startMessage);
            result = await Task.Run(() =>
            {
                AndroidJNI.AttachCurrentThread();
                try
                {
                    return work();
                }
                finally
                {
                    AndroidJNI.DetachCurrentThread();
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            result = "That didn't work. The log has the details.";
        }
        finally
        {
            working = false;
        }
        Say(result);
    }

    private async void UpdateMods()
    {
        if (IsBusy()) return;
        PojlibInstance target = instance;
        await Run("Updating the mods you added to " + target.instanceName + "...", () =>
            JNIStorage.apiClass.CallStatic<string>("updateAddedMods", JNIStorage.activity, JNIStorage.instancesObj, target.raw));
        // An update can add mods that others need
        if (isActiveAndEnabled && instance == target) refresh();
    }

    private async void CopyInstance()
    {
        if (IsBusy()) return;
        PojlibInstance target = instance;
        await Run("Copying " + target.instanceName + " with its worlds. This can take a few minutes...", () =>
            JNIStorage.apiClass.CallStatic<string>("copyInstance", JNIStorage.instancesObj, target.raw));
        if (isActiveAndEnabled)
            windowHandler.InstanceInfoUnsetter(); // Back to the list, which has the copy now
        else
            JNIStorage.instance.UpdateInstances();
    }

    private void ShowBackups()
    {
        if (IsBusy()) return;
        if (backupWindow == null) backupWindow = BackupWindow.Make(windowHandler.logoutWindow);
        PojlibInstance target = instance;
        backupWindow.Open(JNIStorage.apiClass.CallStatic<AndroidJavaObject[]>("getWorldBackups", target.raw), backup =>
        {
            if (IsBusy()) return;
            Run("Restoring the world " + backup.Get<string>("world") + "...", () =>
                JNIStorage.apiClass.CallStatic<string>("restoreWorldBackup", target.raw, backup));
        });
    }

    public static HashSet<string> DisabledMods(PojlibMod[] mods)
    {
        HashSet<string> disabled = new HashSet<string>();
        foreach (PojlibMod mod in mods)
        {
            if (mod.disabled) disabled.Add(mod.slug.ToLower());
        }
        return disabled;
    }

    // Adds a button to the row of a mod that turns it on or off
    public void AddToggle(GameObject row, string slug, bool enabled)
    {
        PojlibInstance target = instance;
        TMP_Text title = row.transform.GetChild(1).GetComponent<TMP_Text>();
        TMP_Text description = row.transform.GetChild(2).GetComponent<TMP_Text>();
        title.rectTransform.offsetMax -= new Vector2(ToggleWidth + 10, 0);
        description.rectTransform.offsetMax -= new Vector2(ToggleWidth + 10, 0);

        // A second line of the name would be drawn over the description
        title.enableWordWrapping = false;
        title.overflowMode = description.overflowMode = TextOverflowModes.Truncate;

        GameObject toggle = null;
        void ShowState()
        {
            toggle.GetComponentInChildren<TMP_Text>(true).text = enabled ? "On" : "Off";
            title.alpha = description.alpha = enabled ? 1 : 0.4f;
        }

        toggle = UiCopy.CopyButton(updateButton, row.transform, "Toggle", "", () =>
        {
            if (IsBusy()) return;
            if (JNIStorage.apiClass.CallStatic<bool>("setModEnabled", JNIStorage.instancesObj, target.raw, slug, !enabled))
            {
                enabled = !enabled;
                ShowState();
            }
            else
            {
                Say("QuestCraft needs this mod, so it can't be turned off.");
            }
        });
        RectTransform area = (RectTransform)toggle.transform;
        // The update button is turned around, because its page is. The rows are turned back already
        area.localRotation = Quaternion.identity;
        area.anchorMin = area.anchorMax = new Vector2(1, 0.5f);
        area.pivot = new Vector2(0.5f, 0.5f);
        area.anchoredPosition = new Vector2(-75 - ToggleWidth / 2, 0);
        area.sizeDelta = new Vector2(ToggleWidth, 45);
        // The label is wider than this small button
        RectTransform label = toggle.GetComponentInChildren<TMP_Text>(true).rectTransform;
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        ShowState();
    }
}
