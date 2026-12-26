using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Asks for the name of a new offline account. It's made from copies of the sign out window and of the mod
// search's text field, so it looks like the rest of the launcher.
public class OfflineAccountWindow : MonoBehaviour
{
    private const string Question = "Name for the offline account:";

    private TMP_Text message;
    private TMP_InputField nameField;

    // Gets the name, and returns a message for the player if it can't be used or an empty string if it worked
    private Func<string, string> create;

    public static OfflineAccountWindow Make(GameObject logoutWindow, KeyboardHandler keyboard, Func<string, string> create)
    {
        GameObject window = Instantiate(logoutWindow, logoutWindow.transform.parent);
        window.name = "OfflineAccountMenu";
        window.SetActive(false);

        OfflineAccountWindow result = window.AddComponent<OfflineAccountWindow>();
        result.create = create;

        RectTransform popout = (RectTransform)window.transform.Find("Popout");
        popout.sizeDelta = new Vector2(popout.sizeDelta.x, 220);

        result.message = popout.Find("Text (TMP)").GetComponent<TMP_Text>();
        ((RectTransform)result.message.transform).anchoredPosition = new Vector2(-12, 62);

        Transform createButton = popout.Find("Logout");
        createButton.name = "Create";
        createButton.GetComponentInChildren<TMP_Text>(true).text = "Create";
        SetClick(createButton.gameObject, result.Submit);
        SetClick(popout.Find("Back").gameObject, result.Close);
        SetClick(window, result.Close);
        // Otherwise a tap that just misses the text field closes the window, because it goes on to the background
        popout.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

        result.nameField = Instantiate(keyboard.FieldTemplate, popout);
        result.nameField.name = "OfflineName";
        RectTransform field = (RectTransform)result.nameField.transform;
        field.anchorMin = field.anchorMax = field.pivot = new Vector2(0.5f, 0.5f);
        field.anchoredPosition3D = new Vector3(0, 6, 0);
        field.sizeDelta = new Vector2(320, 40);
        result.nameField.onValueChanged = new TMP_InputField.OnChangeEvent();
        result.nameField.onEndEdit = new TMP_InputField.SubmitEvent();
        result.nameField.onSubmit = new TMP_InputField.SubmitEvent();
        result.nameField.contentType = TMP_InputField.ContentType.Standard;
        result.nameField.characterLimit = 16;
        // The launcher's keyboard writes to the field without selecting it, so a tap doesn't have to do anything
        result.nameField.transition = Selectable.Transition.None;
        result.nameField.interactable = false;
        result.nameField.image.color = new Color(1, 1, 1, 0.1f);
        result.nameField.text = "";
        if (result.nameField.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "Steve";
            placeholder.alpha = 0.4f;
        }
        result.nameField.gameObject.SetActive(true);
        keyboard.offlineName = result.nameField;

        return result;
    }

    // Replaces the click event, because a copied button still does what the original does
    private static void SetClick(GameObject target, UnityEngine.Events.UnityAction action)
    {
        Button button = target.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
    }

    public void Open()
    {
        message.text = Question;
        nameField.text = "";
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    private void Submit()
    {
        string error = create(nameField.text);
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
