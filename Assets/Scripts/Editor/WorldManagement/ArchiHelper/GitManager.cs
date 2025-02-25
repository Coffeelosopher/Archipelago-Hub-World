using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class GitManager : MonoBehaviour
{
    private static string gitReadToken = "fAHsg_chDrvEa54mB7yX";
    private static string repoURL = $"https://oauth2:{gitReadToken}@gitlab.rlp.net/top/25s/hub-world/communitycontent.git";
    private static string appDataPath = AppDataManager.appDataPath;
    private static string workingRepo = System.IO.Path.Combine(appDataPath, "gitmanager", "workingrepo");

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
    
    public static void AddBundleToSparse(string bundleName)
    {
        RunGitCommand(workingRepo, $"add {bundleName}.bundle", 
            () => Debug.Log("Adding bundle to tracking"));
        CheckoutReapplyCommand();
        CheckoutCommand();
    }
    public static void AddUnityPackageToSparse(string unityPackageName)
    {
        RunGitCommand(workingRepo, $"add {unityPackageName}.unitypackage", 
            () => Debug.Log("Adding unitypackage to tracking"));
        CheckoutReapplyCommand();
        CheckoutCommand();
    }
    
    
    #region commands
    private static void RunGitCommand(string workingDir, string arguments, Action onComplete = null)
    {
        var startInfo = new ProcessStartInfo
        {
            WorkingDirectory = workingDir,
            FileName = "git",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process();
        process.StartInfo = startInfo;
        process.OutputDataReceived += (s, e) => LogOutput(e.Data);
        process.ErrorDataReceived += (s, e) => LogError(e.Data);
    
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
        RunGitCommand(workingRepo, $"-c credential.helper= clone --filter=blob:none --no-checkout {repoURL} .", 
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
    private static void LogOutput(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            Debug.Log("[OUTPUT] " + data);
            File.AppendAllText("output_log.txt", "[OUTPUT] " + data + Environment.NewLine);
        }
    }
    private static void LogError(string data)
    {
        if (!string.IsNullOrEmpty(data))
        {
            Debug.LogError("[ERROR] " + data);
            File.AppendAllText("error_log.txt", "[ERROR] " + data + Environment.NewLine);
        }
    }
    #endregion commands
}
