using UnityEngine;

public class AppDataManager : MonoBehaviour
{
    public static string appDataPath = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static string configPath = System.IO.Path.Combine(appDataPath, "settings", "login.json");
    
    public static string getUsername()
    {
        checkLoginFile();
        
        // Read and parse the JSON file for the username
        string jsonContent = System.IO.File.ReadAllText(configPath);
        string username = "";
        try
        {
            var json = JsonUtility.FromJson<LoginData>(jsonContent);
            return json.username;
        }
        catch
        {
            Debug.Log("Failed to parse login.json.");
            return "";
        }
    }

    //for simpler code usage
    public static void login(string username) { loginLogoutHandler(username, true); }

    public static void logout() { loginLogoutHandler("", false); }
    
    private static void loginLogoutHandler(string username, bool login)
    {
        
        if (login && (username == "inf####" || string.IsNullOrEmpty(username) || username.Length > 40))
        {
            Debug.Log("Invalid username.");
            return;
        }
        
        
        string jsonContent = System.IO.File.ReadAllText(configPath);
        try
        {
            var json = JsonUtility.FromJson<LoginData>(jsonContent);
            json.username = login ? username : "";
            jsonContent = JsonUtility.ToJson(json);
            System.IO.File.WriteAllText(configPath, jsonContent);
        }
        catch
        {
            Debug.Log("Failed to parse login.json.");
        }
    }
    
    private static void checkLoginFile()
    {
        // Check if the file exists
        // if not initialize it with an empty username
        if (!System.IO.File.Exists(configPath))
        {
            Debug.Log("Login settings not found at: " + configPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(configPath));
            System.IO.File.WriteAllText(configPath, "{\"username\":\"\"}");
        }
        
    }

    public void updateUsername()
    {
        
    }

    
    
    // Helper class for JSON deserialization
    [System.Serializable]
    private class LoginData
    {
        public string username;
    }
}
