using System.Windows;
using EbonholdAddonUpdater.Services;

namespace EbonholdAddonUpdater;

public partial class AddAddonDialog : Window
{
    public string RepoUrl { get; private set; } = "";
    public string AddonName { get; private set; } = "";

    private bool _nameEditedByUser;

    public AddAddonDialog()
    {
        InitializeComponent();
        NameBox.TextChanged += (_, _) => _nameEditedByUser = true;
    }

    private void RepoUrlBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (_nameEditedByUser) return;
        try
        {
            var (_, repo) = GitHubService.ParseRepo(RepoUrlBox.Text);
            NameBox.Text = repo;
            _nameEditedByUser = false; // ParseRepo succeeding shouldn't count as a manual edit
        }
        catch
        {
            // Not a parseable repo yet (user is still typing) — leave the name field alone.
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(RepoUrlBox.Text))
        {
            MessageBox.Show(this, "Enter a GitHub repo URL.", "Ebonhold Addon Updater",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            GitHubService.ParseRepo(RepoUrlBox.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Ebonhold Addon Updater",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        RepoUrl = RepoUrlBox.Text.Trim();
        AddonName = string.IsNullOrWhiteSpace(NameBox.Text) ? RepoUrl : NameBox.Text.Trim();
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
