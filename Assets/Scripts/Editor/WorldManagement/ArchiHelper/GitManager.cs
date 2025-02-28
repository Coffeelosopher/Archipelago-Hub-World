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
    private static string gitReadToken = "fAHsg_chDrvEa54mB7yX";
    private static string baseURL = "gitlab.rlp.net/top/25s/hub-world/communitycontent.git";
    private static string mainRepoURL = $"https://gitlab.rlp.net/top/25s/hub-world/game-hub-world.git";
    private static string pullRepoURL = $"https://oauth2:{gitReadToken}@{baseURL}";
    private static string appDataPath = AppDataManager.appDataPath;
    public static string workingRepo = System.IO.Path.Combine(appDataPath, "gitmanager", "workingrepo");
    public static string unityRepo = "./";
    public static string txtOutputPath = System.IO.Path.Combine(appDataPath, "gitmanager", "onlineRepo.txt");
    public static string jsonOutputPath = System.IO.Path.Combine(appDataPath, "gitmanager", "onlineRepoSorted.json");

    public static async Task SparseRefreshRepoAsync()
    {
        await Task.Run(() => RefreshRepo());
    }


    public static Task RefreshRepo()
    {
        if (CheckGitInitialized())
        {
            PullCommand();
        }
        else
        {
            CloneCommand();
            SparseInitCommand();
            SparseSetCommand();
            CheckoutReapplyCommand();
            CheckoutCommand();
        }

        return Task.CompletedTask;
    }
    
    public static void AddBundleToSparse(string bundleName, string moveToPath)
    {
        string moveToPathRelative = Path.Combine(AppDataManager.getUsername(), bundleName, "game.bundle").Replace("\\", "/");
        
        Debug.LogWarning("HERE:"+moveToPathRelative+":HERE");
        
        RunGitCommand(workingRepo, $"add {moveToPathRelative}", 
            () => Debug.Log("Adding bundle to tracking"));
        //add path to sparse
        RunGitCommand(workingRepo, $"sparse-checkout add /{moveToPathRelative}", 
            () => Debug.Log("Adding bundle to sparse"));
        
        CommitCommand();
        
        CheckoutReapplyCommand();
        CheckoutCommand();
        
        PushCommand();
    }
    public static void AddUnityPackageToSparse(string unityPackageName)
    {
        RunGitCommand(workingRepo, $"add {unityPackageName}.unitypackage", 
            () => Debug.Log("Adding unitypackage to tracking"));
        CheckoutReapplyCommand();
        CheckoutCommand();

    }
    public static void addWorldToSparse(string worldName)
    {
        //add entire world folder to sparse with subfolders and files
        //path: workingRepo/AppDataManager.GetUsername()/worldName/*
        RunGitCommand(unityRepo, $"sparse-checkout add /Assets/UserContent/{AppDataManager.getUsername()}/{worldName}", 
            () => Debug.Log("Adding world to tracking"));
        //add to tracking
        CheckoutReapplyCommand();
        CheckoutCommand();
    }



    



    public static void getOnlineWorlds()
    {
        RunGitCommand(workingRepo, "ls-tree -r origin/dev-ArchiHelper --name-only Assets/UserContent/",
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
    
    
    public void DownloadWorld(string worldName)
    {
        //add world folder to sparse
        addWorldToSparse(worldName);
        //commit
        CommitCommand();
        //push
        PushCommand();
        
        
    }
    
    
    
    
    #region commands
    private static void RunGitCommand(string workingDir, string arguments, Action onComplete = null, bool outputToFile = false)
    {
        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = outputToFile ? "./" : workingDir,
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
    
    private static void CheckDirectory()
    {
        if (!System.IO.Directory.Exists(workingRepo))
        {
            System.IO.Directory.CreateDirectory(workingRepo);
        }
    }
    private static bool CheckGitInitialized()
    {
        CheckDirectory();
        Debug.Log("Checking git repo local");
        return System.IO.Directory.Exists(System.IO.Path.Combine(workingRepo, ".git"));
    }
    
    private static void PullCommand()
    {
        Debug.Log("starting pull");
        RunGitCommand(workingRepo, "-c credential.helper= pull", 
            () => Debug.Log("Pulling Repo"));
    }
    
    private static void CloneCommand()
    {
        RunGitCommand(workingRepo, $"-c credential.helper= clone --filter=blob:none --no-checkout {pullRepoURL} .", 
            () => Debug.Log("Cloning Repo"));
    }

    private static void SparseInitCommand()
    {
        RunGitCommand(workingRepo, "sparse-checkout init --no-cone", 
            () => Debug.Log("Init Sparse"));
    }

    private static void SparseSetCommand()
    {
        RunGitCommand(workingRepo, "sparse-checkout set * !*.unitypackage !*.bundle", 
            () => Debug.Log("Set Sparse"));
    }

    private static void CheckoutReapplyCommand()
    {
        RunGitCommand(workingRepo, "sparse-checkout reapply", 
            () => Debug.Log("Sparse Reapply"));
    }

    private static void CheckoutCommand()
    {
        RunGitCommand(workingRepo, "checkout", 
            () => Debug.Log("Checkout"));
    }
    private static void CommitCommand()
    {
        RunGitCommand(workingRepo, "commit -m \"Added world\"", 
            () => Debug.Log("Commit"));
    }
    private static void PushCommand()
    {
        RunGitCommand(workingRepo, $"push https://{AppDataManager.getUsername()}@{baseURL} main", 
            () => Debug.Log("Push"));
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
