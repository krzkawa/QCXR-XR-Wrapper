using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Serialization;

public class LoginHandler : MonoBehaviour
{
    bool isLoggedIn;
    
    [SerializeField] private TMP_Dropdown accountDropdown;
    public List<ConfigHandler.Accounts> accounts = new();
    private Dictionary<string, string> accountUUIDMap = new();
    private string configPath;
    private string configFile;
    public GameObject loginText;
    public WindowHandler handler;
    public UIHandler UIHandler;
    public bool isDemoMode;
    public static bool IsTestApp => Application.identifier.EndsWith(".mojotest");
    
    public string selectedAccountUsername = "Add Account";
    private string selectedAccountUUID;
    private const string AddAccount = "Add Account";
    private const string AddOfflineAccount = "Add Offline Account";
    private OfflineAccountWindow offlineAccountWindow;
    public SkinHandler skinHandler;
    private ConfigHandler.Config config;

    public void Start()
    {
	    configPath = Application.persistentDataPath + "/launcher.conf";
	    if (!File.Exists(configPath))
	    {
		    File.Create(configPath).Close();
	    }
	    configFile = File.ReadAllText(configPath);
	    config = JsonConvert.DeserializeObject<ConfigHandler.Config>(configFile);
	    AddTestDemoAccount();
	    ParseAccounts();
	    Login();
    }
	
    // The separate test app gets an account for Minecraft's own demo mode, so the engine can be tested
    // without signing in. It's the same kind of account that Pojlib makes when the player doesn't own the game.
    private void AddTestDemoAccount()
    {
	    if (Application.platform != RuntimePlatform.Android || !IsTestApp) return;
	    if (config?.accounts == null || config.accounts.Any(account => account != null)) return;

	    const string username = "DemoMode";
	    const string uuid = "00000000-0000-0000-0000-000000000000";
	    using AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
	    using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
	    using AndroidJavaObject filesDir = activity.Call<AndroidJavaObject>("getFilesDir");
	    string accountsDir = filesDir.Call<string>("getAbsolutePath") + "/accounts";
	    Directory.CreateDirectory(accountsDir);
	    File.WriteAllText(accountsDir + "/" + uuid + ".json", 
		    $"{{\"accessToken\":\"0\",\"uuid\":\"{uuid}\",\"username\":\"{username}\",\"isDemoMode\":true,\"expiresOn\":0}}");

	    config.accounts.Add(new ConfigHandler.Accounts { username = username, uuid = uuid });
	    File.WriteAllText(configPath, JsonConvert.SerializeObject(config, Formatting.Indented));
    }

    public void Login()
    {
	    if (Application.platform != RuntimePlatform.Android) return;
	    string selected = accountDropdown.options[accountDropdown.value].text;
	    if (selected == AddOfflineAccount)
	    {
		    OpenOfflineAccountWindow();
		    return;
	    }

	    isLoggedIn = false;
	    selectedAccountUsername = selected;
	    selectedAccountUUID = accountUUIDMap[selected];
	    Debug.Log(selectedAccountUUID);
	    loginText.SetActive(true);
	    JNIStorage.apiClass.CallStatic("login", JNIStorage.activity, selectedAccountUsername == AddAccount ? null : selectedAccountUUID);
	    CheckVerification();
    }

    // An offline account can have the same name as an official one
    private static string Label(ConfigHandler.Accounts account)
    {
	    return account.offline ? account.username + " (offline)" : account.username;
    }

    private static bool HasOfficialAccount()
    {
	    return Application.platform == RuntimePlatform.Android
	           && JNIStorage.apiClass.CallStatic<bool>("hasOfficialAccount", JNIStorage.activity);
    }

    // Shows the account that is in use in the list, for example after "Add Account" or "Add Offline Account"
    private void ShowSelectedAccount()
    {
	    int index = accounts.FindIndex(account => account.uuid == selectedAccountUUID);
	    accountDropdown.SetValueWithoutNotify(Mathf.Max(index, 0));
    }

    private void OpenOfflineAccountWindow()
    {
	    ShowSelectedAccount();
	    if (!HasOfficialAccount())
	    {
		    UIHandler.SetAndShowError("Add an official Minecraft account first. Offline accounts are available after that.");
		    return;
	    }

	    if (offlineAccountWindow == null)
	    {
		    offlineAccountWindow = OfflineAccountWindow.Make(handler.logoutWindow, GetComponent<KeyboardHandler>(), CreateOfflineAccount);
	    }
	    offlineAccountWindow.Open();
    }

    private string CreateOfflineAccount(string username)
    {
	    string error = JNIStorage.apiClass.CallStatic<string>("createOfflineAccount", JNIStorage.activity, username);
	    if (string.IsNullOrEmpty(error))
	    {
		    JNIStorage.accountObj = JNIStorage.apiClass.GetStatic<AndroidJavaObject>("currentAcc");
		    FinishLogin();
	    }
	    return error;
    }

    public void ParseAccounts()
    {
	    accounts.Clear();
	    accountUUIDMap.Clear();

	    // Offline accounts stay saved but hidden while there is no official account
	    bool offlineUnlocked = HasOfficialAccount();
	    accounts.AddRange(config.accounts.Where(account => account != null && (!account.offline || offlineUnlocked)));
	    bool noAccounts = accounts.Count == 0;
	    Debug.Log("Accounts parsed: " + accounts.Count);

	    accounts.Add(new ConfigHandler.Accounts { username = AddAccount, uuid = "null" });
	    accounts.Add(new ConfigHandler.Accounts { username = AddOfflineAccount, uuid = "null" });
	    foreach (var account in accounts)
	    {
		    accountUUIDMap[Label(account)] = account.uuid;
	    }
	    accountDropdown.ClearOptions();
	    accountDropdown.AddOptions(accounts.Select(Label).ToList());

	    if (noAccounts)
	    {
		    Debug.Log("No accounts, using account sign in.");
		    Login();
	    }
    }
    
    private async void CheckVerification() {
	    if (Application.platform != RuntimePlatform.Android) return;
	    while (!isLoggedIn)
	    {
		    await Task.Delay(1500);
		    
		    Debug.Log("Check Login State");
		    if (JNIStorage.accountObj != JNIStorage.apiClass.GetStatic<AndroidJavaObject>("currentAcc"))
		    {
			    JNIStorage.accountObj = JNIStorage.apiClass.GetStatic<AndroidJavaObject>("currentAcc");
			    if (JNIStorage.accountObj != null)
			    {
				    FinishLogin();
			    }
		    }
	    }
    }

    private void FinishLogin()
    {
	    string configFile = File.ReadAllText(configPath);
	    string accName = JNIStorage.accountObj.Get<string>("username");
	    string accUUID = JNIStorage.accountObj.Get<string>("uuid");
	    bool offline = JNIStorage.accountObj.Get<bool>("isOffline");
	    Debug.Log("Logged Into " + accName + " | " + accUUID);
	    loginText.SetActive(false);
	    isLoggedIn = true;
	    config = JsonConvert.DeserializeObject<ConfigHandler.Config>(configFile);
	    if (config.accounts.All(account => account?.uuid != accUUID))
	    {
		    config.accounts.Add(new ConfigHandler.Accounts { username = accName, uuid = accUUID, offline = offline });
	    }
	    isDemoMode = JNIStorage.accountObj.Get<bool>("isDemoMode");
	    selectedAccountUsername = accName;
	    selectedAccountUUID = accUUID;

	    ParseAccounts();
	    ShowSelectedAccount();
	    config.lastSelectedAccount = accountDropdown.value;
	    File.WriteAllText(configPath, JsonConvert.SerializeObject(config, Formatting.Indented));

	    // The name of an offline account can belong to someone else, so it doesn't get that player's skin
	    handler.LoadAv(offline ? "MHF_Steve" : accName);
    }
    
    public void RemoveAccount()
    {
	    JNIStorage.accountObj = null;
	    JNIStorage.apiClass.CallStatic<bool>("removeAccount", JNIStorage.activity, selectedAccountUUID);
	    
	    configFile = File.ReadAllText(configPath);
	    config = JsonConvert.DeserializeObject<ConfigHandler.Config>(configFile);
	    
	    config.accounts.RemoveAll(account => account?.uuid == selectedAccountUUID);
	    config.lastSelectedAccount = 0;
	    string JSON = JsonConvert.SerializeObject(config, Formatting.Indented);
	    File.WriteAllText(configPath, JSON);

	    isDemoMode = false;
	    handler.LogoutWindowUnsetter();
	    ParseAccounts();
	    if (accounts.First().username != AddAccount)
	    {
		    // Without accounts, ParseAccounts already starts the sign in
		    Login();
	    }
	    handler.LoadAv(accounts.First().offline ? "MHF_Steve" : accounts.First().username);
    }
}
