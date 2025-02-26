using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build.Content;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.Build.Profile;
using UnityEngine.SocialPlatforms;

public static class ADManagerEditor
{
    private const string GroupName = "archihelper";

    public static void AddSceneToAddressables(string folderPath, string worldName)
    {

        // Setup Addressables
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("Addressables not initialized. Create settings via Window/Asset Management/Addressables/Groups");
            return;
        }
        
        

        // Create or find group
        AddressableAssetGroup group = GetOrCreateGroup(settings);
        
        //create list of entrys in group, then iterate through and remove them
        List<AddressableAssetEntry> entries = group.entries.ToList();
        foreach (AddressableAssetEntry entry in entries)
        {
            group.RemoveAssetEntry(entry);
        }
        
        
        
        
        string gameScenePath = Path.Combine(folderPath, worldName + ".unity");

        // Add scene and dependencies
        AddAssetToGroup(gameScenePath, group, settings);
        //AddDependenciesToGroup(scenePath, group, settings);

        AssetDatabase.SaveAssets();
        Debug.Log($"Added {worldName} and dependencies to Addressables group {GroupName}");
        
        BuildAddressableGroup(group, settings);
        
    }
    
    private static void BuildAddressableGroup(AddressableAssetGroup group, AddressableAssetSettings settings)
    {
        
        string buildPath = Path.Combine(AppDataManager.appDataPath, "gitmanager", "bundleoutput");
        
        //remove old bundles by deleting the files in the folder NOT THE FOLDER
        if (Directory.Exists(buildPath))
        {
            foreach (string file in Directory.GetFiles(buildPath))
            {
                File.Delete(file);
            }
        }
        
        
        
        //find the Addressable Profile "ArchiHelper" and modify the Local.BuildPath to the workingRepo
        string profileID = settings.profileSettings.GetProfileId("ArchiHelper");
        settings.profileSettings.SetValue(profileID, "Local.BuildPath", buildPath);
        
        //build the addressables
        AddressableAssetSettings.BuildPlayerContent();
        
        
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
    
}