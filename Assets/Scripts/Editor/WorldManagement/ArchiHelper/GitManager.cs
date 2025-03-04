using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Unity.Plastic.Newtonsoft.Json;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class GitManager : MonoBehaviour
{
    private static string appDataPath = AppDataManager.appDataPath;
    public static string txtOutputPath = System.IO.Path.Combine(appDataPath, "gitmanager", "onlineRepo.txt");
    public static string jsonOutputPath = System.IO.Path.Combine(appDataPath, "gitmanager", "onlineRepoSorted.json");

    public static async Task SparseRefreshRepoAsync()
    {
        //await Task.Run(() => RefreshRepo());
        //sleep 3s
        await Task.Delay(3000);
    }

    public static void getOnlineWorlds()
    {
        RunGitCommand("ls-tree -r origin/dev-ArchiHelper --name-only Assets/UserContent/",
            () => Debug.Log("Getting online worlds"), true);

        var lines = File.ReadAllLines(txtOutputPath);
        var regex = new Regex(@"^Assets/UserContent/(?<username>[^/]+)/(?<world>[^/]+)/", RegexOptions.Compiled);
        var userWorlds = new Dictionary<string, HashSet<string>>();

        foreach (var line in lines)
        {
            var match = regex.Match(line);
            if (match.Success)
            {
                string username = match.Groups["username"].Value;
                string world = match.Groups["world"].Value;
                if (!userWorlds.ContainsKey(username))
                    userWorlds[username] = new HashSet<string>();
                userWorlds[username].Add(world);
            }
        }

        var entry = userWorlds.FirstOrDefault();
        if (entry.Key == null)
            return;

        var result = new
        {
            Users = userWorlds.Select(uw => new
            {
                Username = uw.Key,
                Worlds = uw.Value.ToList()
            }).ToList()
        };

        var json = JsonConvert.SerializeObject(result, Formatting.Indented);
        File.WriteAllText(jsonOutputPath, json);
    }
    
    
    //archihelper page functions
    
    public void downloadWorld(string username, string worldName)
    {
        string path = $"Assets/UserContent/{username}/{worldName}";
        RunGitCommand($"sparse-checkout add {path}",
            () => Debug.Log("Adding world to Sparse"), false);
        RunGitCommand($"sparse-checkout reapply",
            () => Debug.Log("Reapplying Sparse"), false);
        RunGitCommand($"checkout {path}",
            () => Debug.Log("Checking out dev-ArchiHelper"), false);
    }
    
    public void uploadupdateWorld(string username, string worldName)
    {
        string path = $"Assets/UserContent/{username}/{worldName}";
        string metaPath = $"Assets/UserContent/{username}/{worldName}.meta";
        RunGitCommand($"reset --mixed HEAD",
            () => Debug.Log("resetting HEAD"), false);
        var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
        //add meta file to files
        files = files.Append(metaPath).ToArray();
        Debug.LogError("Files: " + files.Length);
        foreach (var file in files)
        {
            RunGitCommand($"add {file} --sparse",
                () => Debug.Log($"Adding {file}"), false);
        }
        RunGitCommand($"commit -m \"Update {worldName}\"",
            () => Debug.Log("Committing"), false);
        RunGitCommand($"push origin dev-ArchiHelper",
            () => Debug.Log("Pushing"), false);
    }
    
    public void deleteWorld(string username, string worldName)
    {
        string path = $"Assets/UserContent/{username}/{worldName}";
        RunGitCommand($"reset --mixed HEAD",
            () => Debug.Log("resetting HEAD"), false);
        RunGitCommand($"rm -r {path}",
            () => Debug.Log("Removing world"), false);
        RunGitCommand($"commit -m \"Delete {worldName}\"",
            () => Debug.Log("Committing"), false);
        RunGitCommand($"push origin dev-ArchiHelper",
            () => Debug.Log("Pushing"), false);
        RunGitCommand($"sparse-checkout remove {path}",
            () => Debug.Log("Removing world from Sparse"), false);
        RunGitCommand($"sparse-checkout reapply",
            () => Debug.Log("Reapplying Sparse"), false);
        RunGitCommand("checkout -- .", 
            () => Debug.Log("Checking out dev-ArchiHelper"), false);
    }

    
    
    
    
    #region commands
    private static void RunGitCommand(string arguments, Action onComplete = null, bool outputToFile = false)
    {
        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = "./",
            FileName = "git",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process();
        process.StartInfo = startInfo;
        if (outputToFile)
        {
            File.WriteAllText(txtOutputPath, string.Empty);
            process.OutputDataReceived += (s, e) => LogTreeOutput(e.Data);
        }
        else
        {
            process.OutputDataReceived += (s, e) => LogOutput(e.Data);
            process.ErrorDataReceived += (s, e) => LogError(e.Data);
        }
        
        
        Debug.LogError("Executing in: " + Environment.CurrentDirectory);
    
        process.Start();
        process.BeginOutputReadLine(); // Start listening for output
        process.BeginErrorReadLine();  // Start listening for errors
        process.WaitForExit();
    
        onComplete?.Invoke();
        
    }
    
    private static void LogOutput(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            Debug.Log("[OUTPUT] " + data);
            //File.AppendAllText(txtOutputPath, "[OUTPUT] " + data + Environment.NewLine);
        }
    }
    
    private static void LogTreeOutput(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            File.AppendAllText(txtOutputPath, data + Environment.NewLine);
        }
    }
    private static void LogError(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            Debug.Log("[ERROR] " + data);
            //File.AppendAllText(txtOutputPath, "[ERROR] " + data + Environment.NewLine);
        }
    }
    #endregion commands
    
    
    public class WorldInfo
    {
        public string Username { get; set; }
        public string WorldName { get; set; }
    }
}
