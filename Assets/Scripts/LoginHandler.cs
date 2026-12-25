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
		isLoggedIn = false;
	    selectedAccountUsername = accountDropdown.options[accountDropdown.value].text;
	    selectedAccountUUID = accountUUIDMap[selectedAccountUsername];
	    Debug.Log(selectedAccountUUID);
	    loginText.SetActive(true);
	    JNIStorage.apiClass.CallStatic("login", JNIStorage.activity, selectedAccountUsername == "Add Account" ? null : selectedAccountUUID);
	    CheckVerification();
    }

    public void ParseAccounts()
    {
	    accounts.Clear();
	    accountUUIDMap.Clear();

	    int i = 0;
	    foreach (var account in config.accounts.Where(account => account != null))
	    {
		    Debug.Log("Account " + i++);
		    accounts.Add(account);
		    accountUUIDMap[account.username] = account.uuid;
		    Debug.Log("Account " + i++ + " added.");
	    }

	    Debug.Log("Accounts parsed.");
	    ConfigHandler.Accounts addAccount = new ConfigHandler.Accounts { username = "Add Account", uuid = "null" };

	    if (accounts.Count == 0)
	    {
		    Debug.Log("No accounts, using account sign in.");
		    accounts.Add(addAccount);
		    accountUUIDMap[addAccount.username] = addAccount.uuid;
		    accountDropdown.ClearOptions();
		    accountDropdown.AddOptions(accounts.Select(account => account.username).ToList());
		    Login();
	    }
	    else
	    {
		    accounts.Add(addAccount);
		    accountUUIDMap[addAccount.username] = addAccount.uuid;
		    accountDropdown.ClearOptions();
		    accountDropdown.AddOptions(accounts.Select(account => account.username).ToList());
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
				    string configFile = File.ReadAllText(configPath);
				    string accName = JNIStorage.apiClass.GetStatic<string>("profileName");
				    string accUUID = JNIStorage.apiClass.GetStatic<string>("profileUUID");
				    Debug.Log("Logged Into " + accName + " | " + accUUID);
				    loginText.SetActive(false);
				    isLoggedIn = true;
				    config = JsonConvert.DeserializeObject<ConfigHandler.Config>(configFile);
				    bool accExists = config.accounts.Any(account => account.username == accName);
				    if (config.accounts.All(account => account.uuid != accUUID))
				    {
					    config.accounts.Add(new ConfigHandler.Accounts { username = accName, uuid = accUUID });
				    }

				    config.lastSelectedAccount = accountDropdown.value;
				    string JSON = JsonConvert.SerializeObject(config, Formatting.Indented);
				    File.WriteAllText(configPath, JSON);
				    isDemoMode = JNIStorage.apiClass.GetStatic<bool>("isDemoMode");
				    if (!accExists)
				    {
					    ParseAccounts();
				    }

				    selectedAccountUsername = accName;
				    selectedAccountUUID = accUUID;
				    if (accName != "Add Account")
				    {
					    handler.LoadAv(selectedAccountUsername);
				    }
				    else
				    {
					    handler.LoadAv(accName);
				    }
			    }
		    }
	    }
    }
    
    public void RemoveAccount()
    {
	    JNIStorage.accountObj = null;
	    JNIStorage.apiClass.CallStatic<bool>("removeAccount", JNIStorage.activity, selectedAccountUUID);
	    
	    configFile = File.ReadAllText(configPath);
	    config = JsonConvert.DeserializeObject<ConfigHandler.Config>(configFile);
	    
	    config.accounts.RemoveAll(account => account.username == selectedAccountUsername);
	    config.lastSelectedAccount = 0;
	    string JSON = JsonConvert.SerializeObject(config, Formatting.Indented);
	    File.WriteAllText(configPath, JSON);
	    
	    accountDropdown.ClearOptions();
	    accountDropdown.AddOptions(accounts.Select(account => account.username).ToList());
	    selectedAccountUsername = accounts.First().username;

	    handler.LogoutWindowUnsetter();
	    ParseAccounts();
	    handler.LoadAv(selectedAccountUsername);
    }
}