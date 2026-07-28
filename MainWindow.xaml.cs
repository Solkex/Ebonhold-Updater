using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;
using EbonholdAddonUpdater.Models;
using EbonholdAddonUpdater.Services;

namespace EbonholdAddonUpdater;

public partial class MainWindow : Window
{
    private readonly AppConfig _config;
    private readonly ObservableCollection<AddonEntry> _addons = new();
    private readonly ICollectionView _view;

    public MainWindow()
    {
        InitializeComponent();

        var isFirstRun = !ConfigStore.ConfigFileExists();
        _config = ConfigStore.Load();
        if (isFirstRun)
            _config.Addons = DefaultAddons.Seed();

        FolderBox.Text = _config.AddonFolder ?? "";
        TokenBox.Password = _config.GitHubToken ?? "";

        foreach (var record in _config.Addons)
        {
            _addons.Add(new AddonEntry
            {
                Name = record.Name,
                Category = record.Category,
                Author = record.Author,
                Description = record.Description,
                Kind = record.Kind,
                RepoUrl = record.RepoUrl,
                StaticUrl = record.StaticUrl,
                PrimaryFolderName = record.PrimaryFolderName,
                InstalledRef = record.InstalledRef,
                InstalledDisplay = record.InstalledDisplay,
                InstalledFolders = new List<string>(record.InstalledFolders),
                LatestDisplay = record.Kind == SourceKind.Static ? "—" : "",
                Status = "Unknown"
            });
        }

        _view = CollectionViewSource.GetDefaultView(_addons);
        _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(AddonEntry.Category)));
        AddonGrid.ItemsSource = _view;

        if (isFirstRun) SaveConfig();
        RefreshBadge();

        if (string.IsNullOrWhiteSpace(_config.AddonFolder))
            _ = AutoDetectFolderAsync();
    }

    private async Task AutoDetectFolderAsync()
    {
        FooterText.Text = "Looking for your WoW installation...";
        var found = await WowFolderFinder.FindAddOnsFolderAsync();

        if (!string.IsNullOrWhiteSpace(_config.AddonFolder)) return; // user browsed manually while we were scanning

        if (found != null)
        {
            _config.AddonFolder = found;
            FolderBox.Text = found;
            SaveConfig();
            FooterText.Text = $"Found your AddOns folder automatically: {found}";
        }
        else
        {
            FooterText.Text = "Couldn't find your WoW installation automatically — click Browse to select your AddOns folder.";
        }
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select your AddOns folder",
            InitialDirectory = string.IsNullOrWhiteSpace(_config.AddonFolder) ? "" : _config.AddonFolder
        };

        if (dialog.ShowDialog(this) == true)
        {
            _config.AddonFolder = dialog.FolderName;
            FolderBox.Text = dialog.FolderName;
            SaveConfig();
        }
    }

    private void TokenBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _config.GitHubToken = TokenBox.Password;
        SaveConfig();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var term = SearchBox.Text.Trim();
        SearchPlaceholder.Visibility = term.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        _view.Filter = string.IsNullOrEmpty(term)
            ? null
            : o => o is AddonEntry a && a.Name.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    private void AddAddon_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new AddAddonDialog { Owner = this };
        if (dialog.ShowDialog() != true) return;

        if (_addons.Any(a => string.Equals(a.RepoUrl, dialog.RepoUrl, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(this, "That repo is already in your list.", "Ebonhold Addon Updater",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _addons.Add(new AddonEntry
        {
            Name = dialog.AddonName,
            Category = "My Addons",
            Kind = SourceKind.GitHub,
            RepoUrl = dialog.RepoUrl,
            InstalledRef = "",
            InstalledDisplay = "Not installed",
            Status = "Unknown"
        });

        SaveConfig();
        RefreshBadge();
    }

    private void RemoveAddon_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AddonEntry addon }) return;

        var result = MessageBox.Show(this, $"Remove '{addon.Name}' from the list?\n(This does not delete the addon's files.)",
            "Ebonhold Addon Updater", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        _addons.Remove(addon);
        SaveConfig();
        RefreshBadge();
    }

    private async Task CheckOneAsync(AddonEntry addon, GitHubService github)
    {
        if (addon.Kind == SourceKind.Static)
        {
            addon.LatestDisplay = "—";
            addon.DownloadUrl = addon.StaticUrl;
            addon.Status = !string.IsNullOrWhiteSpace(_config.AddonFolder)
                           && Directory.Exists(Path.Combine(_config.AddonFolder, addon.PrimaryFolderName))
                ? "Installed"
                : "Not installed";
            return;
        }

        // If we previously installed this addon but its folder(s) are gone from disk (user deleted them,
        // moved AddOns folders around, restored a backup, etc.), don't trust the stale InstalledRef —
        // treat it as not installed so the check reflects what's actually on disk right now.
        if (!string.IsNullOrEmpty(addon.InstalledRef) && !string.IsNullOrWhiteSpace(_config.AddonFolder))
        {
            var stillPresent = addon.InstalledFolders.Count > 0
                && addon.InstalledFolders.All(f => Directory.Exists(Path.Combine(_config.AddonFolder, f)));
            if (!stillPresent)
            {
                addon.InstalledRef = "";
                addon.InstalledDisplay = "Not installed";
                addon.InstalledFolders.Clear();
            }
        }

        addon.Status = "Checking...";
        try
        {
            var (owner, repo) = GitHubService.ParseRepo(addon.RepoUrl);
            var latest = await github.GetLatestAsync(owner, repo);

            addon.LatestRef = latest.Ref;
            addon.LatestDisplay = latest.DisplayName;
            addon.DownloadUrl = latest.DownloadUrl;
            if (string.IsNullOrEmpty(addon.Author)) addon.Author = owner;
            if (string.IsNullOrEmpty(addon.Description))
            {
                var desc = await github.GetRepoDescriptionAsync(owner, repo);
                if (!string.IsNullOrWhiteSpace(desc))
                    addon.Description = desc.Length > 90 ? desc[..87] + "..." : desc;
            }

            if (string.IsNullOrEmpty(addon.InstalledRef))
            {
                // We've never installed this one ourselves, but a folder matching its name might already
                // exist (installed manually, via git clone, or by another tool). We can't know its exact
                // version without a reliable marker, so don't claim "Not installed" — that would invite
                // clicking Install and silently overwriting whatever is already there. Surface it honestly
                // instead so a click is a deliberate "bring this under update-tracking" action.
                var looksAlreadyPresent = !string.IsNullOrWhiteSpace(_config.AddonFolder)
                    && Directory.Exists(Path.Combine(_config.AddonFolder, addon.Name));
                addon.Status = looksAlreadyPresent ? "Installed (untracked)" : "Not installed";
            }
            else
            {
                addon.Status = addon.InstalledRef == latest.Ref ? "Up to date" : "Update available";
            }
        }
        catch (Exception ex)
        {
            addon.Status = $"Error: {ex.Message}";
        }
    }

    private async Task UpdateOneAsync(AddonEntry addon)
    {
        if (string.IsNullOrWhiteSpace(_config.AddonFolder) || !Directory.Exists(_config.AddonFolder))
            throw new InvalidOperationException("Select a valid AddOns folder first.");

        var url = addon.Kind == SourceKind.Static ? addon.StaticUrl : addon.DownloadUrl;
        if (string.IsNullOrEmpty(url))
            throw new InvalidOperationException("Check for updates first.");

        addon.IsBusy = true;
        addon.Status = "Updating...";
        try
        {
            var github = new GitHubService(_config.GitHubToken);
            var installedFolders = await AddonInstaller.InstallUpdateAsync(github.HttpClient, url, _config.AddonFolder, addon.Name);

            if (addon.Kind == SourceKind.Static)
            {
                addon.InstalledDisplay = "Installed";
                addon.Status = "Installed";
            }
            else
            {
                addon.InstalledRef = addon.LatestRef ?? "";
                addon.InstalledDisplay = addon.LatestDisplay;
                addon.InstalledFolders = installedFolders;
                addon.Status = "Up to date";
            }

            SaveConfig();
        }
        finally
        {
            addon.IsBusy = false;
        }
    }

    private async void CheckAll_Click(object sender, RoutedEventArgs e)
    {
        var github = new GitHubService(_config.GitHubToken);
        FooterText.Text = "Checking for updates...";

        foreach (var addon in _addons)
            await CheckOneAsync(addon, github);

        FooterText.Text = "Done checking for updates.";
        RefreshBadge();
    }

    private async void UpdateAll_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_config.AddonFolder) || !Directory.Exists(_config.AddonFolder))
        {
            MessageBox.Show(this, "Select a valid AddOns folder first.", "Ebonhold Addon Updater",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var github = new GitHubService(_config.GitHubToken);
        FooterText.Text = "Checking for updates...";
        foreach (var addon in _addons)
            await CheckOneAsync(addon, github);

        var toUpdate = _addons.Where(a => a.CanUpdate).ToList();
        var count = 0;
        foreach (var addon in toUpdate)
        {
            FooterText.Text = $"Updating {addon.Name}... ({++count}/{toUpdate.Count})";
            try
            {
                await UpdateOneAsync(addon);
            }
            catch (Exception ex)
            {
                addon.Status = $"Error: {ex.Message}";
            }
        }

        FooterText.Text = toUpdate.Count == 0 ? "Everything is already up to date." : $"Updated {toUpdate.Count} addon(s).";
        RefreshBadge();
    }

    private async void UpdateAddon_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: AddonEntry addon }) return;

        try
        {
            await UpdateOneAsync(addon);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ebonhold Addon Updater", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        RefreshBadge();
    }

    private void RefreshBadge()
    {
        var count = _addons.Count(a => a.Status == "Not installed" || a.Status == "Update available");
        if (count > 0)
        {
            UpdateBadge.Visibility = Visibility.Visible;
            UpdateBadgeText.Text = count.ToString();
        }
        else
        {
            UpdateBadge.Visibility = Visibility.Collapsed;
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        SaveConfig();
    }

    private void SaveConfig()
    {
        _config.Addons = _addons.Select(a => new AddonRecord
        {
            Name = a.Name,
            Category = a.Category,
            Author = a.Author,
            Description = a.Description,
            Kind = a.Kind,
            RepoUrl = a.RepoUrl,
            StaticUrl = a.StaticUrl,
            PrimaryFolderName = a.PrimaryFolderName,
            InstalledRef = a.InstalledRef,
            InstalledDisplay = a.InstalledDisplay,
            InstalledFolders = new List<string>(a.InstalledFolders)
        }).ToList();

        ConfigStore.Save(_config);
    }
}
