using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Pojlib-release.aar already ships libopenxr_loader.so, so Unity's own copy
// must stay out of the APK. Runs after the OpenXR package's step (order 0).
public class UsePojlibOpenXRLoader : IPreprocessBuildWithReport
{
    public int callbackOrder => 1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android) return;
        foreach (PluginImporter importer in PluginImporter.GetAllImporters())
        {
            if (importer.assetPath.EndsWith("/openxr_loader.aar"))
                importer.SetIncludeInBuildDelegate(path => false);
        }
    }
}
