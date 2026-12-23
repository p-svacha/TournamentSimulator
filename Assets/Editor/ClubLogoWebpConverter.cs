#if UNITY_EDITOR_WIN
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using Debug = UnityEngine.Debug;

/// <summary>
/// Unity can't import .webp images. Whenever a .webp file is added to the club logo folder, this converts it into a .png with the same name
/// (using the WebP decoder built into Windows) and deletes the .webp, so the logo can be loaded as a texture.
/// </summary>
public class ClubLogoWebpConverter : AssetPostprocessor
{
    private const string LOGO_FOLDER = "Assets/Resources/ClubLogos/";
    private const int TIMEOUT_MS = 30000;

    // Decodes the file in $env:WEBP_SRC and saves it as png to $env:WEBP_DST. Paths are passed as environment variables to avoid any quoting issues.
    private const string CONVERT_SCRIPT =
        "$ErrorActionPreference = 'Stop'; " +
        "Add-Type -AssemblyName PresentationCore; " +
        "$fs = [IO.File]::OpenRead($env:WEBP_SRC); " +
        "try { " +
        "  $decoder = [Windows.Media.Imaging.BitmapDecoder]::Create($fs, 'None', 'OnLoad'); " +
        "  $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder; " +
        "  $encoder.Frames.Add($decoder.Frames[0]); " +
        "  $out = [IO.File]::Create($env:WEBP_DST); " +
        "  try { $encoder.Save($out) } finally { $out.Close() } " +
        "} finally { $fs.Close() }";

    /// <summary>
    /// Also converts .webp logos that are already in the folder whenever the editor loads (e.g. ones added before this converter existed).
    /// </summary>
    [InitializeOnLoadMethod]
    private static void ConvertExistingLogos()
    {
        if (!Directory.Exists(LOGO_FOLDER)) return;
        List<string> webpLogos = Directory.GetFiles(LOGO_FOLDER, "*.webp").Select(p => p.Replace('\\', '/')).ToList();
        if (webpLogos.Count == 0) return;

        EditorApplication.delayCall += () =>
        {
            foreach (string webpPath in webpLogos) ConvertToPng(webpPath);
        };
    }

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        List<string> webpLogos = importedAssets.Concat(movedAssets)
            .Where(p => p.StartsWith(LOGO_FOLDER) && Path.GetExtension(p).ToLowerInvariant() == ".webp")
            .Distinct()
            .ToList();
        if (webpLogos.Count == 0) return;

        // Run after the current import has finished, since the conversion creates and deletes assets
        EditorApplication.delayCall += () =>
        {
            foreach (string webpPath in webpLogos) ConvertToPng(webpPath);
        };
    }

    private static void ConvertToPng(string webpAssetPath)
    {
        if (!File.Exists(webpAssetPath)) return; // Already handled

        string pngAssetPath = Path.ChangeExtension(webpAssetPath, ".png");

        ProcessStartInfo startInfo = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{CONVERT_SCRIPT}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        startInfo.EnvironmentVariables["WEBP_SRC"] = Path.GetFullPath(webpAssetPath);
        startInfo.EnvironmentVariables["WEBP_DST"] = Path.GetFullPath(pngAssetPath);

        using (Process process = Process.Start(startInfo))
        {
            string error = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(TIMEOUT_MS))
            {
                process.Kill();
                Debug.LogError($"Converting club logo {webpAssetPath} to png timed out.");
                return;
            }
            if (process.ExitCode != 0 || !File.Exists(pngAssetPath))
            {
                Debug.LogError($"Converting club logo {webpAssetPath} to png failed (exit code {process.ExitCode}):\n{error}");
                return;
            }
        }

        AssetDatabase.DeleteAsset(webpAssetPath);
        AssetDatabase.ImportAsset(pngAssetPath);
        Debug.Log($"Converted club logo {webpAssetPath} to {pngAssetPath}.");
    }
}
#endif
