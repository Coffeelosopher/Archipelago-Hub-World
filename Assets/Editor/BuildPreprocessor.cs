using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class BuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;
    private const string MainScenePath = "Assets/Scenes/Hub/Scenes/SampleScene.unity";
    
    public void OnPreprocessBuild(BuildReport report)
    { 
        Debug.Log("Preprocessing build...");
        BuildOrderHelper.EnsureMainSceneAtIndexZero();
    }
}
