using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class ADManagerEditor
{
    private const string GroupName = "SceneBundles";

    [MenuItem("Assets/Add to ADManager", false, 20)]
    private static void AddSceneToAddressables()
    {
        
        var selected = Selection.activeObject;
        if (!(selected is SceneAsset sceneAsset)) return;

        string scenePath = AssetDatabase.GetAssetPath(selected);
        
        // Remove from build settings
        RemoveFromSceneList(scenePath);

        // Setup Addressables
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("Addressables not initialized. Create settings via Window/Asset Management/Addressables/Groups");
            return;
        }

        // Create or find group
        AddressableAssetGroup group = GetOrCreateGroup(settings);

        // Add scene and dependencies
        AddAssetToGroup(scenePath, group, settings);
        //AddDependenciesToGroup(scenePath, group, settings);

        AssetDatabase.SaveAssets();
        Debug.Log($"Added {sceneAsset.name} and dependencies to Addressables group {GroupName}");
    }

    [MenuItem("Assets/Add to ADManager", true)]
    private static bool ValidateAddSceneToAddressables()
    {
        return Selection.activeObject is SceneAsset;
    }

    private static void RemoveFromSceneList(string scenePath)
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.path != scenePath)
            .Select(scene => scene.path)
            .ToArray();
        EditorBuildSettings.scenes = scenes.Select(scene => new EditorBuildSettingsScene(scene, true)).ToArray();
    }

    private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings)
    {
        AddressableAssetGroup group = settings.FindGroup(GroupName);
        if (group == null)
        {
            group = settings.CreateGroup(GroupName, false, false, true, 
                new List<AddressableAssetGroupSchema> { 
                    settings.DefaultGroup.Schemas[0], 
                    settings.DefaultGroup.Schemas[1] 
                });
            
            // Configure bundle settings
            BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
            schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            schema.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.OnlyHash;
        }
        return group;
    }

    private static void AddAssetToGroup(string assetPath, AddressableAssetGroup group, AddressableAssetSettings settings)
    {
        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
        entry.address = Path.GetFileNameWithoutExtension(assetPath);
    }

    private static void AddDependenciesToGroup(string assetPath, AddressableAssetGroup group, AddressableAssetSettings settings)
    {
        string[] dependencies = AssetDatabase.GetDependencies(assetPath, true);
        
        foreach (string dependency in dependencies)
        {
            // Skip scenes, scripts, and the original asset
            if (dependency.EndsWith(".cs") || 
                dependency.EndsWith(".unity") || 
                dependency == assetPath) continue;

            // Skip folders and non-assets
            if (AssetDatabase.IsValidFolder(dependency)) continue;
            if (string.IsNullOrEmpty(AssetDatabase.GUIDFromAssetPath(dependency).ToString())) continue;

            AddAssetToGroup(dependency, group, settings);
        }
    }
}