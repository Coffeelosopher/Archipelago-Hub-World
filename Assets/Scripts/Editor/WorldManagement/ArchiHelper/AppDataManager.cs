using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class AppDataManager : MonoBehaviour
{
    public static string appDataPath = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static string _configPath = System.IO.Path.Combine(appDataPath, "settings", "login.json");
    public static string jsonOutputPath = System.IO.Path.Combine(appDataPath, "gitmanager", "localRepo.json");

    
    public static string GetUsername()
    {
        CheckLoginFile();
        
        // Read and parse the JSON file for the username
        string jsonContent = System.IO.File.ReadAllText(_configPath);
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
    public static void Login(string username) { LoginLogoutHandler(username, true); }

    public static void Logout() { LoginLogoutHandler("", false); }
    
    private static void LoginLogoutHandler(string username, bool login)
    {
        
        if (login && (username == "inf####" || string.IsNullOrEmpty(username) || username.Length > 40))
        {
            Debug.Log("Invalid username.");
            return;
        }
        
        
        string jsonContent = System.IO.File.ReadAllText(_configPath);
        try
        {
            var json = JsonUtility.FromJson<LoginData>(jsonContent);
            json.username = login ? username : "";
            jsonContent = JsonUtility.ToJson(json);
            System.IO.File.WriteAllText(_configPath, jsonContent);
        }
        catch
        {
            Debug.Log("Failed to parse login.json.");
        }
    }
    
    private static void CheckLoginFile()
    {
        if (!System.IO.File.Exists(_configPath))
        {
            Debug.Log("Login settings not found at: " + _configPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_configPath));
            System.IO.File.WriteAllText(_configPath, "{\"username\":\"\"}");
        }
    }
    
    
    public static void GetLocalWorlds()
    {
        string[] userFolders = AssetDatabase.GetSubFolders("Assets/UserContent");
        List<UserData> usersList = new List<UserData>();

        foreach (string folder in userFolders)
        {
            // Benutzername extrahieren
            string username = folder.Substring(folder.LastIndexOf('/') + 1);
            string[] worldFolders = AssetDatabase.GetSubFolders(folder);
            List<string> worlds = new List<string>();

            foreach (string world in worldFolders)
            {
                // Weltname extrahieren
                string worldName = world.Substring(world.LastIndexOf('/') + 1);
                worlds.Add(worldName);
                Debug.Log("World: " + worldName);
            }

            usersList.Add(new UserData { Username = username, Worlds = worlds.ToArray() });
        }

        // In den Wrapper packen, um JsonUtility zu nutzen
        UsersWrapper wrapper = new UsersWrapper { Users = usersList.ToArray() };
        string json = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(jsonOutputPath, json);
        Debug.Log("JSON geschrieben nach: " + jsonOutputPath);
    }

    private List<string> GetUserWorldsFromJson(string jsonPath)
    {
        if (!System.IO.File.Exists(jsonPath))
        {
            Debug.Log($"File not found: {jsonPath}");
            return new List<string>();
        }

        string jsonContent = System.IO.File.ReadAllText(jsonPath);
        try
        {
            var json = JsonUtility.FromJson<UsersWrapper>(jsonContent);
            foreach (UserData user in json.Users)
            {
                if (user.Username == GetUsername())
                {
                    return user.Worlds.ToList() ?? new List<string>();
                }
            }
            return new List<string>(); // User not found
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to parse {jsonPath}: {e.Message}");
            return new List<string>();
        }
    }

    public List<string> GetMyLocalWorlds()
    {
        List<string> localWorlds = GetUserWorldsFromJson(jsonOutputPath);//offline folders
        return localWorlds;
    }

    public List<string>  GetMyOnlineWorlds()
    {
        List<string>  onlineWorlds = GetUserWorldsFromJson(GitManager.jsonOutputPath); //git json (online repo)
        List<string>  localWorlds = GetUserWorldsFromJson(jsonOutputPath);
        return onlineWorlds.Except(localWorlds).ToList();
    }
    
    public List<string>  GetALLMyOnlineWorlds()
    {
        List<string> onlineWorlds = GetUserWorldsFromJson(GitManager.jsonOutputPath); //git json (online repo)
        return onlineWorlds;
    }

    
    
    // Helper class for JSON deserialization
    [System.Serializable]
    private class LoginData
    {
        public string username;
    }
    
    [System.Serializable]
    public class UserData
    {
        public string Username;
        public string[] Worlds;
    }
    
    [System.Serializable]
    public class UsersWrapper
    {
        public UserData[] Users;
    }
}
