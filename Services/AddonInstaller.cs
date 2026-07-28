using System.IO;
using System.IO.Compression;
using System.Net.Http;

namespace EbonholdAddonUpdater.Services;

public static class AddonInstaller
{
    // Downloads the zip at downloadUrl, extracts it, locates the folder(s) that contain a .toc file
    // (that's what actually gets loaded by WoW), and installs each one into addonsFolder.
    // Returns the top-level folder names actually written, so the caller can later verify on disk
    // whether a previously-installed addon is still present rather than trusting stale bookkeeping.
    public static async Task<List<string>> InstallUpdateAsync(HttpClient http, string downloadUrl, string addonsFolder, string fallbackName)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "EbonholdAddonUpdater", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);
        var zipPath = Path.Combine(workDir, "download.zip");
        var extractDir = Path.Combine(workDir, "extracted");
        var installedFolders = new List<string>();

        try
        {
            using (var resp = await http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                resp.EnsureSuccessStatusCode();
                await using var fileStream = File.Create(zipPath);
                await resp.Content.CopyToAsync(fileStream);
            }

            ZipFile.ExtractToDirectory(zipPath, extractDir);

            var tocDirs = FindTocDirectories(extractDir);
            if (tocDirs.Count == 0)
                throw new InvalidOperationException("No .toc file found in the downloaded archive — nothing to install.");

            foreach (var tocDir in tocDirs)
            {
                // If the .toc sits right at the extraction root (no per-addon subfolder in the archive),
                // install it under the addon's configured name instead of GitHub's "repo-sha" wrapper name.
                var folderName = string.Equals(Path.GetFullPath(tocDir), Path.GetFullPath(extractDir), StringComparison.OrdinalIgnoreCase)
                    ? fallbackName
                    : Path.GetFileName(tocDir.TrimEnd(Path.DirectorySeparatorChar));

                var target = Path.Combine(addonsFolder, folderName);
                if (Directory.Exists(target))
                    Directory.Delete(target, recursive: true);

                CopyDirectory(tocDir, target);
                installedFolders.Add(folderName);
            }
        }
        finally
        {
            try { Directory.Delete(workDir, recursive: true); } catch { /* best effort cleanup */ }
        }

        return installedFolders;
    }

    // Finds the shallowest directories containing a .toc file, and does not recurse further into them.
    // Addons commonly bundle their own copies of shared libraries (e.g. Details/Libs/DF/LibDFramework-1.0.toc)
    // which also contain a .toc — those must stay nested under the addon, not get hoisted out as their own
    // top-level install (which would scatter shared libs like LibStub loose in AddOns and break the addon).
    private static List<string> FindTocDirectories(string root)
    {
        var result = new List<string>();

        void Walk(string dir)
        {
            if (Directory.EnumerateFiles(dir, "*.toc").Any())
            {
                result.Add(dir);
                return;
            }

            foreach (var sub in Directory.EnumerateDirectories(dir))
                Walk(sub);
        }

        Walk(root);
        return result;
    }

    private static void CopyDirectory(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.EnumerateFiles(sourceDir))
            File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), overwrite: true);

        foreach (var subDir in Directory.EnumerateDirectories(sourceDir))
            CopyDirectory(subDir, Path.Combine(targetDir, Path.GetFileName(subDir)));
    }
}
