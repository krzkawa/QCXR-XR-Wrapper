using System.Threading.Tasks;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

public class KeyboardHandler : MonoBehaviour
{
    [SerializeField] private TMP_InputField searchBox;
    [SerializeField] private TMP_InputField ramSetter;
    [SerializeField] private TMP_InputField instanceEditor;
    [SerializeField] private GameObject keyboard;
    public AudioSource keyPop;
    private static bool isShift;

    // The window for a new offline account, which only exists after it was opened once. It draws the name itself.
    [HideInInspector] public OfflineAccountWindow offlineAccountWindow;
    private bool IsNamingAccount => offlineAccountWindow != null && offlineAccountWindow.isActiveAndEnabled;

    // The text field that the keys write to, or null if none is open
    private TMP_InputField ActiveField
    {
        get
        {
            if (searchBox.IsActive()) return searchBox;
            if (ramSetter.IsActive()) return ramSetter;
            return instanceEditor.IsActive() ? instanceEditor : null;
        }
    }

    private void Awake()
    {
        // The launcher has its own keyboard, and the app doesn't declare the Quest's one. A field that still tries to
        // open that one fails again in every frame while it's selected, and typed text gets lost.
        foreach (TMP_InputField field in FindObjectsOfType<TMP_InputField>(true))
        {
            field.shouldHideSoftKeyboard = true;
        }
    }

    private void Update()
    {
        keyboard.SetActive(IsNamingAccount || ActiveField != null);
    }

    private void Write(string text)
    {
        if (IsNamingAccount)
        {
            offlineAccountWindow.Write(text);
            keyPop.Play();
            return;
        }

        TMP_InputField field = ActiveField;
        if (field == null) return;
        field.text += text;
        keyPop.Play();
    }

    public void KeyPress(string key)
    {
        Write(isShift ? key.ToUpper() : key.ToLower());
    }

    public void BackspacePress()
    {
        if (IsNamingAccount)
        {
            offlineAccountWindow.Backspace();
            keyPop.Play();
            return;
        }

        TMP_InputField field = ActiveField;
        if (field == null || field.text.Length == 0) return;
        field.text = field.text.Remove(field.text.Length - 1, 1);
        keyPop.Play();
    }

    public void ShiftPress()
    {
        ShiftPressTask();
    }

    private async Task ShiftPressTask()
    {
        isShift = !isShift;
        // var keys = keyboard.GetNamedChild("Keys").GetChildGameObjects().GetComponentsInChildren<TMP_Text>();
        //
        // foreach (var key in keys)
        // {
        //     key.text = isShift ? key.text.ToLower() : key.text.ToUpper();
        // }
        
        keyPop.Play();
    }

    public void SpacePress()
    {
        // Names can't have spaces, and the keyboard has no key for an underscore
        Write(IsNamingAccount ? "_" : " ");
    }
}