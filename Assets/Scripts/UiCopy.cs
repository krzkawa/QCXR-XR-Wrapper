using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Helps to make new windows and buttons from copies of the ones in the scene, so that they look the same
public static class UiCopy
{
    // The translations would put the texts of the original back
    public static void StopTranslations(GameObject target)
    {
        foreach (TMP_Text text in target.GetComponentsInChildren<TMP_Text>(true))
        {
            foreach (MonoBehaviour component in text.GetComponents<MonoBehaviour>())
            {
                // A component is null if its script is missing
                if (component != null && component != text) component.enabled = false;
            }
        }
    }

    // Replaces the click event, because a copied button still does what the original does
    public static void SetClick(GameObject target, UnityAction action)
    {
        Button button = target.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
    }

    public static GameObject CopyButton(GameObject original, Transform parent, string name, string text, UnityAction action)
    {
        GameObject copy = Object.Instantiate(original, parent);
        copy.name = name;
        StopTranslations(copy);
        copy.GetComponentInChildren<TMP_Text>(true).text = text;
        SetClick(copy, action);
        return copy;
    }

    // Gives a button the shape of a window with a lighter color
    public static void MakeBox(GameObject button, Image window)
    {
        Image background = button.GetComponent<Image>();
        background.sprite = window.sprite;
        background.type = window.type;
        background.pixelsPerUnitMultiplier = window.pixelsPerUnitMultiplier;
        background.color = new Color(1, 1, 1, 0.1f);
    }
}
