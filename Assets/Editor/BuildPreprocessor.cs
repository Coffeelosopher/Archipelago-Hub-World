using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// A build preprocessor that ensures the main scene is at index zero before the build.
/// </summary>
public class BuildPreprocessor : IPreprocessBuildWithReport
{
    /// <summary>
    /// Gets the callback order for the build preprocessor.
    /// </summary>
    public int callbackOrder => 0;
    
    /// <summary>
    /// Called before the build process starts.
    /// Ensures the main scene is at index zero.
    /// </summary>
    /// <param name="report">The build report.</param>
    public void OnPreprocessBuild(BuildReport report)
    { 
        BuildOrderHelper.EnsureMainSceneAtIndexZero();
    }
}
