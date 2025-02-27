using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// A build preprocessor that ensures the main scene is at index zero before the build.
/// </summary>
public class BuildPreprocessor : IPreprocessBuildWithReport
{
    /// <summary>
    /// Gets the callback order for the build preprocessor.
    /// </summary>
    public int callbackOrder => 0;
    
    public void OnPreprocessBuild(BuildReport report)
    { 
        BuildOrderHelper.EnsureMainSceneAtIndexZero();
    }
}
