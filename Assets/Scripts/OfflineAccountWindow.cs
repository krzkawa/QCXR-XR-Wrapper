using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Asks for the name of a new offline account. It's made from a copy of the sign out window, so it looks like
// the rest of the launcher. The name is a plain label, because the text in a copied input field wasn't drawn.
public class OfflineAccountWindow : MonoBehaviour
{
    private const string Question = "Name for the offline account:";
    private const string Hint = "Type a name";
    private const int MaxLength = 16;

    public string PlayerName { get; private set; } = "";

    private TMP_Text message;
    private TMP_Text nameLabel;

    // Gets the name, and returns a message for the player if it can't be used or an empty string if it worked
    private Func<string, string> create;

    public static OfflineAccountWindow Make(GameObject logoutWindow, KeyboardHandler keyboard, Func<string, string> create)
    {
        GameObject window = Instantiate(logoutWindow, logoutWindow.transform.parent);
        window.name = "OfflineAccountMenu";
        window.SetActive(false);

        OfflineAccountWindow result = window.AddComponent<OfflineAccountWindow>();
        result.create = create;

        UiCopy.StopTranslations(window);

        RectTransform popout = (RectTransform)window.transform.Find("Popout");
        popout.sizeDelta = new Vector2(popout.sizeDelta.x, 220);

        result.message = popout.Find("Text (TMP)").GetComponent<TMP_Text>();
        ((RectTransform)result.message.transform).anchoredPosition = new Vector2(-12, 62);

        Transform createButton = popout.Find("Logout");
        result.nameLabel = MakeNameBox(createButton.gameObject, popout);
        createButton.name = "Create";
        createButton.GetComponentInChildren<TMP_Text>(true).text = "Create";
        UiCopy.SetClick(createButton.gameObject, result.Submit);
        UiCopy.SetClick(popout.Find("Back").gameObject, result.Close);
        UiCopy.SetClick(window, result.Close);
        // Otherwise a tap on the name closes the window, because it goes on to the background
        popout.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        keyboard.offlineAccountWindow = result;
        return result;
    }

    // A copy of the button without its function, in the colors of a text field
    private static TMP_Text MakeNameBox(GameObject button, RectTransform popout)
    {
        GameObject box = Instantiate(button, popout);
        box.name = "Name";
        box.GetComponent<Button>().enabled = false;
        Destroy(box.GetComponent<Button>());

        RectTransform area = (RectTransform)box.transform;
        area.anchorMin = area.anchorMax = area.pivot = new Vector2(0.5f, 0.5f);
        area.anchoredPosition = new Vector2(0, 6);
        area.sizeDelta = new Vector2(320, 44);

        UiCopy.MakeBox(box, popout.GetComponent<Image>());

        TMP_Text label = box.GetComponentInChildren<TMP_Text>(true);
        label.enableWordWrapping = false;
        return label;
    }

    public void Write(string text)
    {
        if (PlayerName.Length + text.Length > MaxLength) return;
        SetName(PlayerName + text);
    }

    public void Backspace()
    {
        if (PlayerName.Length > 0) SetName(PlayerName.Substring(0, PlayerName.Length - 1));
    }

    private void SetName(string value)
    {
        PlayerName = value;
        nameLabel.text = value.Length > 0 ? value : Hint;
        nameLabel.alpha = value.Length > 0 ? 1 : 0.4f;
    }

    public void Open()
    {
        message.text = Question;
        SetName("");
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    private void Submit()
    {
        string error = create(PlayerName);
        if (string.IsNullOrEmpty(error))
        {
            Close();
        }
        else
        {
            message.text = error;
        }
    }

    private void Close()
    {
        gameObject.SetActive(false);
    }
}
