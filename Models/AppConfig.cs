namespace EbonholdAddonUpdater.Models;

public class AppConfig
{
    public string? AddonFolder { get; set; }
    public string? GitHubToken { get; set; }
    public List<AddonRecord> Addons { get; set; } = new();
}

// Plain serializable record persisted to disk (the WPF-bound AddonEntry wraps this at runtime)
public class AddonRecord
{
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";
    public string Description { get; set; } = "";
    public SourceKind Kind { get; set; } = SourceKind.GitHub;
    public string RepoUrl { get; set; } = "";
    public string StaticUrl { get; set; } = "";
    public string PrimaryFolderName { get; set; } = "";
    public string InstalledRef { get; set; } = "";
    public string InstalledDisplay { get; set; } = "Not installed";
    public List<string> InstalledFolders { get; set; } = new();
}
