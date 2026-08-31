using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Two fixes applied after Unity generates the Gradle project:
/// 1. Disables Jetifier in gradle.properties (was causing namespace collisions via AAR transforms).
/// 2. Patches unityandroidpermissions.aar whose AndroidManifest.xml incorrectly declares
///    package="com.google.ar.core", conflicting with :arcore_client:.
/// </summary>
public class DisableJetifierPostProcessor : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 99;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        PatchGradleProperties(path);
        PatchUnityAndroidPermissionsAar(path);
    }

    // -------------------------------------------------------------------------
    // Fix 1: disable Jetifier
    // -------------------------------------------------------------------------
    static void PatchGradleProperties(string unityLibraryPath)
    {
        string gradlePropertiesPath = Path.GetFullPath(
            Path.Combine(unityLibraryPath, "..", "gradle.properties"));

        if (!File.Exists(gradlePropertiesPath))
        {
            Debug.LogWarning($"[BuildFix] gradle.properties not found at: {gradlePropertiesPath}");
            return;
        }

        string contents = File.ReadAllText(gradlePropertiesPath);

        if (contents.Contains("android.enableJetifier=true"))
        {
            contents = contents.Replace("android.enableJetifier=true", "android.enableJetifier=false");
            File.WriteAllText(gradlePropertiesPath, contents);
            Debug.Log("[BuildFix] gradle.properties: set android.enableJetifier=false");
        }
        else if (!contents.Contains("android.enableJetifier"))
        {
            contents += "\nandroid.enableJetifier=false\n";
            File.WriteAllText(gradlePropertiesPath, contents);
            Debug.Log("[BuildFix] gradle.properties: appended android.enableJetifier=false");
        }
    }

    // -------------------------------------------------------------------------
    // Fix 2: patch unityandroidpermissions.aar manifest namespace
    // -------------------------------------------------------------------------
    static void PatchUnityAndroidPermissionsAar(string unityLibraryPath)
    {
        string aarPath = Path.Combine(unityLibraryPath, "libs", "unityandroidpermissions.aar");
        if (!File.Exists(aarPath))
        {
            Debug.LogWarning($"[BuildFix] unityandroidpermissions.aar not found at: {aarPath}");
            return;
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "unityandroidpermissions_fix");
        if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        Directory.CreateDirectory(tempDir);

        string extractedDir = Path.Combine(tempDir, "extracted");
        string repackedPath = Path.Combine(tempDir, "repacked.aar");

        try
        {
            ZipFile.ExtractToDirectory(aarPath, extractedDir);

            string manifestPath = Path.Combine(extractedDir, "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("[BuildFix] AndroidManifest.xml not found inside unityandroidpermissions.aar");
                return;
            }

            string manifest = File.ReadAllText(manifestPath);
            if (!manifest.Contains("package=\"com.google.ar.core\""))
            {
                Debug.Log("[BuildFix] unityandroidpermissions.aar manifest is already clean. No change needed.");
                return;
            }

            string fixedManifest = manifest.Replace(
                "package=\"com.google.ar.core\"",
                "package=\"com.unity.androidpermissions\"");

            File.WriteAllText(manifestPath, fixedManifest, Encoding.UTF8);

            // Repack
            ZipFile.CreateFromDirectory(extractedDir, repackedPath);
            File.Copy(repackedPath, aarPath, overwrite: true);

            Debug.Log("[BuildFix] Patched unityandroidpermissions.aar: replaced com.google.ar.core namespace");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}