using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Plastic.Newtonsoft.Json;
using UnityEngine;
using Debug = UnityEngine.Debug;

    public class GitManager : MonoBehaviour
    {
        private static string _appDataPath = AppDataManager.AppDataPath;
        public static string txtOutputPath = Path.Combine(_appDataPath, "gitmanager", "onlineRepo.txt");

        public static string jsonOnlineRepoPath = Path.Combine(_appDataPath, "gitmanager", "onlineRepoSorted.json");

        public static async Task SparseRefreshRepoAsync()
        {
            //await Task.Run(() => RefreshRepo());
            //sleep 3s
            await Task.Delay(3000);
        }
        
        
        public static void InitAppdata()
        {
            if (!Directory.Exists(System.IO.Path.GetDirectoryName(txtOutputPath)))
            {
                Debug.Log("Login settings not found at: " + txtOutputPath);
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(txtOutputPath));
            }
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
                string processedLine = DecodeGitOctalEscapes(line.Trim().Trim('"'));
                var match = regex.Match(processedLine);
                if (match.Success)
                {
                    string username = match.Groups["username"].Value;
                    string world = match.Groups["world"].Value;
                    if (!userWorlds.ContainsKey(username))
                        userWorlds[username] = new HashSet<string>();
                    userWorlds[username].Add(world);
                }
            }

            if (userWorlds.Count == 0)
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
            File.WriteAllText(jsonOnlineRepoPath, json);
        }
        
        

        private static string DecodeGitOctalEscapes(string input)
        {
            var regex = new Regex(@"\\([0-7]{3})", RegexOptions.Compiled);
            var bytes = new List<byte>();
            int lastIndex = 0;

            foreach (Match match in regex.Matches(input))
            {
                // Add preceding text
                if (match.Index > lastIndex)
                {
                    string textBefore = input.Substring(lastIndex, match.Index - lastIndex);
                    bytes.AddRange(Encoding.UTF8.GetBytes(textBefore));
                }

                // Convert octal to byte
                string octal = match.Groups[1].Value;
                bytes.Add((byte)Convert.ToInt32(octal, 8));
                lastIndex = match.Index + match.Length;
            }

            // Add remaining text
            if (lastIndex < input.Length)
            {
                string remaining = input.Substring(lastIndex);
                bytes.AddRange(Encoding.UTF8.GetBytes(remaining));
            }

            return Encoding.UTF8.GetString(bytes.ToArray());
        }


        //archihelper page functions

        public void DownloadWorld(string username, string worldName)
        {
            string path = $"Assets/UserContent/{username}/{worldName}";
            RunGitCommand($"sparse-checkout add \"{path}\"",
                () => Debug.Log("Adding world to Sparse"));
            RunGitCommand($"sparse-checkout reapply",
                () => Debug.Log("Reapplying Sparse"));
            RunGitCommand($"checkout {path}",
                () => Debug.Log("Checking out dev-ArchiHelper"));
        }

        public void UploadUpdateWorld(string username, string worldName)
        {
            string path = $"Assets/UserContent/{username}/{worldName}";
            string metaPath = $"Assets/UserContent/{username}/{worldName}.meta";
            RunGitCommand($"reset --mixed HEAD",
                () => Debug.Log("resetting HEAD"));
            var files = Directory.GetFiles(path, "*", SearchOption.AllDirectories);
            //add meta file to files
            files = files.Append(metaPath).ToArray();
            Debug.LogError("Files: " + files.Length);
            foreach (var file in files)
            {
                RunGitCommand($"add {file} --sparse",
                    () => Debug.Log($"Adding {file}"));
            }

            RunGitCommand($"commit -m \"Update {worldName}\"",
                () => Debug.Log("Committing"));
            RunGitCommand($"push origin dev-ArchiHelper",
                () => Debug.Log("Pushing"));
        }

        public void DeleteWorld(string username, string worldName)
        {
            string path = $"Assets/UserContent/{username}/{worldName}";
            RunGitCommand($"reset --mixed HEAD",
                () => Debug.Log("resetting HEAD"));
            RunGitCommand($"rm -r {path}",
                () => Debug.Log("Removing world"));
            RunGitCommand($"commit -m \"Delete {worldName}\"",
                () => Debug.Log("Committing"));
            RunGitCommand($"push origin dev-ArchiHelper",
                () => Debug.Log("Pushing"));
            RunGitCommand($"sparse-checkout remove {path}",
                () => Debug.Log("Removing world from Sparse"));
            RunGitCommand($"sparse-checkout reapply",
                () => Debug.Log("Reapplying Sparse"));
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


            process.Start();
            process.BeginOutputReadLine(); // Start listening for output
            process.BeginErrorReadLine(); // Start listening for errors
            process.WaitForExit();

            onComplete?.Invoke();

        }

        private static void LogOutput(string data)
        {
            if (!string.IsNullOrEmpty(data))
            {
                //Debug.Log("[OUTPUT] " + data);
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
                //Debug.Log("[ERROR] " + data);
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
