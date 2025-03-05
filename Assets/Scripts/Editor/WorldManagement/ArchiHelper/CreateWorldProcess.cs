
    using UnityEngine;
    using UnityEditor;
    using UnityEditor.SceneTemplate;
    using UnityEditor.SceneManagement;
    using System.Collections.Generic;
    using System.IO;

 
        public class CreateWorldProcess : MonoBehaviour
        {
            private readonly string baseSavePath = $"Assets/UserContent/{AppDataManager.ConfigReader("username")}";


            /// <summary>
            /// Instantiates a new scene from the given template and saves it.
            /// </summary>
            /// <param name="template">The scene template to instantiate.</param>
            /// <param name="projectName"></param>
            public void InstantiateSceneTemplate(SceneTemplateAsset template, string projectName)
            {
                if (template == null)
                {
                    Debug.LogError("Scene template is null!");
                    return;
                }

                if (Application.isPlaying)
                {
                    Debug.LogWarning("Cannot create a new scene while the game is running.");
                    return;
                }

                var sceneFolder = CreateUniqueSceneFolder(projectName);
                var scenePath = Path.Combine(sceneFolder, $"{projectName}.unity"); // Use projectName as scene name

                Debug.Log($"Instantiating scene template: {template.name}, Saving to: {scenePath}");

                var instantiatedScene = SceneTemplateService.Instantiate(template, false).scene;

                // Save the scene inside its dedicated folder
                EditorSceneManager.SaveScene(instantiatedScene, scenePath);
                AssetDatabase.Refresh();

                // Add the scene to the build settings
                AddSceneToBuildSettings(scenePath);
            }

            private string CreateUniqueSceneFolder(string projectName)
            {
                EnsureBaseSavePathExists();



                string folderPath = Path.Combine(baseSavePath, projectName);
                int index = 1;
                string uniqueFolder = folderPath;

                // Ensure unique folder name
                while (Directory.Exists(uniqueFolder))
                {
                    uniqueFolder = $"{folderPath}_{index:D3}";
                    index++;
                }

                Directory.CreateDirectory(uniqueFolder);
                AssetDatabase.Refresh();

                return uniqueFolder;
            }

            private void AddSceneToBuildSettings(string scenePath)
            {
                var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                if (!scenes.Exists(scene => scene.path == scenePath))
                {
                    scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                    EditorBuildSettings.scenes = scenes.ToArray();
                    Debug.Log($"Added {scenePath} to build settings.");

                }
            }

            private void EnsureBaseSavePathExists()
            {
                if (!Directory.Exists(baseSavePath))
                {
                    Directory.CreateDirectory(baseSavePath);
                    AssetDatabase.Refresh();
                }
            }






        }
    