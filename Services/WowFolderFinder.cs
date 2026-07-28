using System.IO;

namespace EbonholdAddonUpdater.Services;

// Looks for an existing WoW 3.3.5 client installation so first-time users don't have to
// manually browse for their AddOns folder. Only ever runs when no folder is configured yet.
public static class WowFolderFinder
{
    private const int MaxDepth = 6;
    private const int MaxDirectoriesPerDrive = 15000;

    private static readonly HashSet<string> SkipNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "$Recycle.Bin", "System Volume Information", "Windows", "ProgramData",
        "Program Files", "Program Files (x86)", "AppData", "Recovery", "PerfLogs", "Config.Msi"
    };

    public static Task<string?> FindAddOnsFolderAsync()
    {
        return Task.Run(() =>
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;

                try
                {
                    var found = SearchDrive(drive.RootDirectory.FullName);
                    if (found != null) return found;
                }
                catch
                {
                    // Inaccessible drive - move on to the next one.
                }
            }

            return null;
        });
    }

    private static string? SearchDrive(string root)
    {
        var visited = 0;
        var queue = new Queue<(string path, int depth)>();
        queue.Enqueue((root, 0));

        while (queue.Count > 0 && visited < MaxDirectoriesPerDrive)
        {
            var (path, depth) = queue.Dequeue();
            if (depth > MaxDepth) continue;

            string[] subDirs;
            try
            {
                subDirs = Directory.GetDirectories(path);
            }
            catch
            {
                continue; // access denied, junction we can't follow, etc.
            }

            foreach (var dir in subDirs)
            {
                visited++;
                var name = Path.GetFileName(dir);
                if (SkipNames.Contains(name)) continue;

                try
                {
                    var attrs = File.GetAttributes(dir);
                    if ((attrs & FileAttributes.ReparsePoint) != 0) continue; // avoid symlink loops

                    if (File.Exists(Path.Combine(dir, "Wow.exe")))
                    {
                        var interfaceDir = Path.Combine(dir, "Interface");
                        if (Directory.Exists(interfaceDir))
                        {
                            var addOns = Path.Combine(interfaceDir, "AddOns");
                            Directory.CreateDirectory(addOns);
                            return addOns;
                        }
                    }
                }
                catch
                {
                    // Skip anything we can't inspect.
                }

                queue.Enqueue((dir, depth + 1));
            }
        }

        return null;
    }
}
