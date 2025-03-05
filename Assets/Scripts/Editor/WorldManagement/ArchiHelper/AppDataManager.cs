using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using System.Linq;
using Unity.Plastic.Newtonsoft.Json;

public class AppDataManager : MonoBehaviour
{
    public  static readonly string AppDataPath = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "Archipelago");
    private static string _configPath = System.IO.Path.Combine(AppDataPath, "settings", "config.json");
    private static readonly string _jsonAssetDatabasePath = System.IO.Path.Combine(AppDataPath, "gitmanager", "localRepo.json");
    
    public static string ConfigReader(string option)
    {
        CheckConfigFile();
        string jsonContent = File.ReadAllText(_configPath);
        try
        {
            var json = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);
            if (json != null && json.TryGetValue(option, out string value))
                return value;

            Debug.LogWarning($"Unsupported configuration option: {option}");
            return "";
        }
        catch (System.Exception ex)
        {
            Debug.Log("Failed to parse login.json: " + ex.Message);
            return "";
        }
    }

    //for simpler code usage
    public static void Login(string username)
    {
        if (username == "username" && !string.IsNullOrEmpty(username))
        {
            if (username == "inf####" || username.Length > 40)
            {
                Debug.Log("Invalid username.");
                return;
            }
        }
        ConfigHandler("username", username);
    }

    public static void Logout() { ConfigHandler("username", ""); }
    
    public static void SetCurrentPage(int page)
    {
        ConfigHandler("selectedPage", page.ToString());
    }
    
    private static void ConfigHandler(string option, string value)
    {
        string jsonContent = System.IO.File.ReadAllText(_configPath);
        try
        {
            var json = JsonUtility.FromJson<ConfigData>(jsonContent);
        
            // Update the appropriate field based on option
            switch (option)
            {
                case "username":
                    json.username = value;
                    break;
                case "selectedPage":
                    json.selectedPage = value;
                    break;
                default:
                    Debug.Log($"Unsupported configuration option: {option}");
                    return;
            }

            jsonContent = JsonUtility.ToJson(json);
            System.IO.File.WriteAllText(_configPath, jsonContent);
        }
        catch
        {
            Debug.Log("Failed to process configuration file.");
        }
    }    
    private static void CheckConfigFile()
    {
        if (!System.IO.File.Exists(_configPath))
        {
            Debug.Log("Login settings not found at: " + _configPath);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_configPath));
            System.IO.File.WriteAllText(_configPath, JsonUtility.ToJson(new ConfigData()));
        }
    }
    
    
    public static void WriteLocalWorldsToJson()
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
            }

            usersList.Add(new UserData { Username = username, Worlds = worlds.ToArray() });
        }

        // In den Wrapper packen, um JsonUtility zu nutzen
        UsersWrapper wrapper = new UsersWrapper { Users = usersList.ToArray() };
        string json = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(_jsonAssetDatabasePath, json);
    }

    private List<string> GetUserWorldsFromJson(string jsonPath, string username)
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
                if (user.Username == username)
                {
                    return user.Worlds.ToList();
                }
            }
            return new List<string>();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to parse {jsonPath}: {e.Message}");
            return new List<string>();
        }
    }

    public List<string> GetMyLocalWorlds()
    {
        List<string> localWorlds = GetUserWorldsFromJson(_jsonAssetDatabasePath, ConfigReader("username"));//offline folders
        return localWorlds;
    }

    public List<string>  GetMyOnlineWorlds()
    {
        List<string>  onlineWorlds = GetUserWorldsFromJson(GitManager.jsonOnlineRepoPath, ConfigReader("username")); //git json (online repo)
        List<string>  localWorlds = GetUserWorldsFromJson(_jsonAssetDatabasePath, ConfigReader("username"));
        return onlineWorlds.Except(localWorlds).ToList();
    }
    
    public List<string>  GetALLMyOnlineWorlds()
    {
        List<string> onlineWorlds = GetUserWorldsFromJson(GitManager.jsonOnlineRepoPath, ConfigReader("username")); //git json (online repo)
        return onlineWorlds;
    }
    
    public List<string> GetFromSpecificUser(string username)
    {
        List<string> onlineWorlds = GetUserWorldsFromJson(GitManager.jsonOnlineRepoPath, username);
        return onlineWorlds;
    }
    
    public List<string> GetAllUsernames()
    {
        string jsonContent = System.IO.File.ReadAllText(GitManager.jsonOnlineRepoPath);
        try
        {
            var json = JsonUtility.FromJson<UsersWrapper>(jsonContent);
            List<string> usernames = new List<string>();
            foreach (UserData user in json.Users)
            {
                usernames.Add(user.Username);
            }
            return usernames;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to parse {GitManager.jsonOnlineRepoPath}: {e.Message}");
            return new List<string>();
        }
    }

    
    
    // Helper class for JSON deserialization
    [System.Serializable]
    private class ConfigData
    {
        public string username;
        public string selectedPage;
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
