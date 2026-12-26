using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Lists the backups of an instance's worlds. It's made from a copy of the sign out window.
public class BackupWindow : MonoBehaviour
{
    private const int RowsPerPage = 5;

    private readonly List<GameObject> rows = new List<GameObject>();
    private TMP_Text title;
    private GameObject previous;
    private GameObject next;
    private AndroidJavaObject[] backups;
    private int page;
    private Action<AndroidJavaObject> restore;

    public static BackupWindow Make(GameObject logoutWindow)
    {
        GameObject window = Instantiate(logoutWindow, logoutWindow.transform.parent);
        window.name = "BackupMenu";
        window.SetActive(false);
        UiCopy.StopTranslations(window);

        BackupWindow result = window.AddComponent<BackupWindow>();
        RectTransform popout = (RectTransform)window.transform.Find("Popout");
        popout.sizeDelta = new Vector2(700, 440);
        result.title = popout.Find("Text (TMP)").GetComponent<TMP_Text>();
        ((RectTransform)result.title.transform).anchoredPosition = new Vector2(-12, 180);
        UiCopy.SetClick(popout.Find("Back").gameObject, result.Close);
        UiCopy.SetClick(window, result.Close);
        // Otherwise a tap between the backups closes the window, because it goes on to the background
        popout.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        GameObject button = popout.Find("Logout").gameObject;
        for (int i = 0; i < RowsPerPage; i++)
        {
            int row = i;
            GameObject box = UiCopy.CopyButton(button, popout, "Backup " + i, "", () => result.Restore(row));
            Place(box, new Vector2(0, 118 - 54 * i), new Vector2(620, 46));
            UiCopy.MakeBox(box, popout.GetComponent<Image>());
            TMP_Text label = box.GetComponentInChildren<TMP_Text>(true);
            label.enableAutoSizing = false;
            label.fontSize = 20;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Truncate;
            label.richText = false; // The names of worlds can contain anything
            result.rows.Add(box);
        }
        // The window is turned around, so the right side has the lower numbers
        result.previous = UiCopy.CopyButton(button, popout, "Previous", "Newer", () => result.Show(result.page - 1));
        Place(result.previous, new Vector2(90, -180), new Vector2(160, 46));
        result.next = UiCopy.CopyButton(button, popout, "Next", "Older", () => result.Show(result.page + 1));
        Place(result.next, new Vector2(-90, -180), new Vector2(160, 46));
        button.SetActive(false);
        return result;
    }

    private static void Place(GameObject target, Vector2 position, Vector2 size)
    {
        RectTransform area = (RectTransform)target.transform;
        area.anchorMin = area.anchorMax = area.pivot = new Vector2(0.5f, 0.5f);
        area.anchoredPosition = position;
        area.sizeDelta = size;
    }

    public void Open(AndroidJavaObject[] newBackups, Action<AndroidJavaObject> onRestore)
    {
        backups = newBackups;
        restore = onRestore;
        Show(0);
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    private void Show(int newPage)
    {
        page = newPage;
        title.text = backups.Length == 0
            ? "There are no backups yet. Your worlds are backed up when you press Play."
            : "Pick a backup. It becomes a new world, and your current one stays.";
        for (int i = 0; i < RowsPerPage; i++)
        {
            int index = page * RowsPerPage + i;
            rows[i].SetActive(index < backups.Length);
            if (index < backups.Length)
                rows[i].GetComponentInChildren<TMP_Text>(true).text = Describe(backups[index]);
        }
        previous.SetActive(page > 0);
        next.SetActive((page + 1) * RowsPerPage < backups.Length);
    }

    private static string Describe(AndroidJavaObject backup)
    {
        DateTime time = DateTimeOffset.FromUnixTimeMilliseconds(backup.Get<long>("time")).LocalDateTime;
        long megabytes = Math.Max(1, backup.Get<long>("size") / 1000000);
        return time.ToString("d MMM HH:mm", CultureInfo.InvariantCulture) + "   " + megabytes + " MB   " + backup.Get<string>("world");
    }

    private void Restore(int row)
    {
        Close();
        restore(backups[page * RowsPerPage + row]);
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
