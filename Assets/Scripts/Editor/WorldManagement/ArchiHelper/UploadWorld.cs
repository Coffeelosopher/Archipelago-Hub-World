using UnityEditor;
using UnityEngine;

public class UploadWorld : MonoBehaviour
{
    public void Upload(string folderpath, string worldName)
    {
        // Upload the world to the server
        Debug.Log($"Uploading world at {folderpath}");
    }
    
    /// <summary>
    /// Recieves the path of the users world
    /// Step 1: Addressable creation
    ///     - Create a new addressable group
    ///     - Add the worldName.scene to the addressable group
    ///     - build the addressables and export to GitManager.workingRepo/AppDataManager.GetUsername()/worldName/game.bundle
    /// Step 2: Island Upload
    ///     - Create a unitypackage of the island.scene in folderpath (with dependencies included)
    ///     - export the Island package to GitManager.workingRepo/AppDataManager.GetUsername()/worldName/island.unitypackage
    /// Step 3: Repo Upload
    ///     - Put the entire folderPath into a unitypackage
    ///     - export the unitypackage to GitManager.workingRepo/AppDataManager.GetUsername()/worldName/repo.unitypackage
    ///
    /// Step 4: Run GitManager.addWorldToSparse(worldName)
    ///     
    ///     
    /// 
    /// </summary>
    public static void Publish(string folderpath, string worldName)
    {
        
        ADManagerEditor.AddSceneToAddressables(folderpath, worldName); //also builds the scene
        
        //move the scene from appDataPath/gitmanager/bundleoutput to workingRepo/AppDataManager.GetUsername()/worldName/game.bundle
        //find the bundle name by regex (starting with archihelper_scenes_all_ and ending with .bundle)
        
        string moveToPath = GitManager.workingRepo + "/" + AppDataManager.getUsername() + "/" + worldName;
        string moveToFilePath = GitManager.workingRepo + "/" + AppDataManager.getUsername() + "/" + worldName + "/game.bundle";
        
        foreach (string file in System.IO.Directory.GetFiles(AppDataManager.appDataPath + "/gitmanager/bundleoutput"))
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(file, @"archihelper_scenes_all_.*\.bundle"))
            {
                Debug.Log("Found bundle: " + file);
                Debug.Log("Moving to: " + moveToPath);
                if (!System.IO.Directory.Exists(moveToPath))
                {
                    System.IO.Directory.CreateDirectory(moveToPath);
                }
                System.IO.File.Move(file, moveToFilePath);
            }
        }
        
        GitManager.AddBundleToSparse(worldName, moveToPath);
        
        //create unitypackage of the island.prefab and dependencies
        string islandPath = folderpath + "/island.prefab";
        string islandPackagePath = GitManager.workingRepo + "/" + AppDataManager.getUsername() + "/" + worldName + "/island.unitypackage";
        AssetDatabase.ExportPackage(islandPath, islandPackagePath, ExportPackageOptions.Recurse);
        
        
        //create unitypackage of the entire folder
        string repoPackagePath = GitManager.workingRepo + "/" + AppDataManager.getUsername() + "/" + worldName + "/repo.unitypackage";
        AssetDatabase.ExportPackage(folderpath, repoPackagePath, ExportPackageOptions.Recurse);
        
        
        
        
    }
        
    
}
