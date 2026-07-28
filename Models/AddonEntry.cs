using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace EbonholdAddonUpdater.Models;

public enum SourceKind
{
    GitHub,
    Static
}

public class AddonEntry : INotifyPropertyChanged
{
    private string _installedRef = "";
    private string _installedDisplay = "Not installed";
    private string _latestDisplay = "";
    private string _status = "Unknown";
    private bool _isBusy;

    private string _description = "";

    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Author { get; set; } = "";

    public string Description
    {
        get => _description;
        set { _description = value; OnChanged(); }
    }

    public SourceKind Kind { get; set; } = SourceKind.GitHub;

    // GitHub-tracked addons
    public string RepoUrl { get; set; } = "";

    // Static (e.g. Warperia) addons: fixed download URL, no version tracking
    public string StaticUrl { get; set; } = "";
    public string PrimaryFolderName { get; set; } = "";

    // Ref actually installed on disk (tag name or commit sha) - GitHub-tracked addons only
    public string InstalledRef
    {
        get => _installedRef;
        set { _installedRef = value; OnChanged(); }
    }

    // Top-level folder names this addon last wrote into the AddOns folder (GitHub-tracked addons only).
    // Used to verify at check-time that the install is still actually present on disk, rather than
    // trusting InstalledRef blindly if the user deleted the folder outside the app.
    public List<string> InstalledFolders { get; set; } = new();

    public string InstalledDisplay
    {
        get => _installedDisplay;
        set { _installedDisplay = value; OnChanged(); }
    }

    public string LatestDisplay
    {
        get => _latestDisplay;
        set { _latestDisplay = value; OnChanged(); OnChanged(nameof(ActionLabel)); }
    }

    // Ref resolved from the last update check (tag name or commit sha) - GitHub-tracked addons only
    public string? LatestRef { get; set; }

    // Resolved download URL for the update button (GitHub: resolved per-check; Static: same as StaticUrl)
    public string? DownloadUrl { get; set; }

    public string Status
    {
        get => _status;
        set { _status = value; OnChanged(); OnChanged(nameof(CanUpdate)); OnChanged(nameof(ActionLabel)); }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnChanged(); OnChanged(nameof(CanUpdate)); OnChanged(nameof(ActionLabel)); }
    }

    public bool CanUpdate => !IsBusy && (Status == "Not installed" || Status == "Update available" || Status == "Installed (untracked)");

    public string ActionLabel => IsBusy ? "Working..."
        : Status switch
        {
            "Not installed" => "Install",
            "Update available" => "Update",
            "Installed (untracked)" => "Update",
            "Installed" => "Installed",
            "Up to date" => "Up to date",
            _ => "Check first"
        };

    private static readonly string[] Palette =
    {
        "#4a90d9", "#d9534f", "#5cb85c", "#e0a72e", "#9b59b6", "#1abc9c", "#e67e22", "#3498db", "#c0392b", "#16a085"
    };

    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[0].ToString().ToUpperInvariant();

    public Brush AvatarBrush
    {
        get
        {
            var hex = Palette[Math.Abs(Name.GetHashCode()) % Palette.Length];
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
