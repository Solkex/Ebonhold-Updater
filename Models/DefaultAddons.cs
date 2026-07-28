namespace EbonholdAddonUpdater.Models;

// Populated into a fresh config on first run only, so new players get a useful list immediately
// without ever overwriting an existing user's customized addon list.
public static class DefaultAddons
{
    public static List<AddonRecord> Seed() => new()
    {
        // Popular addons (fixed download links from Warperia; these pages don't expose a version API,
        // so these are one-click install/reinstall rather than tracked for updates).
        new AddonRecord
        {
            Name = "Details! Damage Meter", Category = "Popular Addons", Author = "Bunny67",
            Description = "Combat damage meter and detailed analytics.",
            Kind = SourceKind.Static, PrimaryFolderName = "Details",
            StaticUrl = "https://warperia.com/wp-content/uploads/2025/11/addon-file-1121-69242af79ffd5.zip"
        },
        new AddonRecord
        {
            Name = "WeakAuras", Category = "Popular Addons", Author = "Stanzilla",
            Description = "Custom triggered alerts, bars, and displays.",
            Kind = SourceKind.Static, PrimaryFolderName = "WeakAuras",
            StaticUrl = "https://warperia.com/wp-content/uploads/2026/07/addon-file-1147-6a63133328b2e.zip"
        },
        new AddonRecord
        {
            Name = "TomTom", Category = "Popular Addons", Author = "Cladhaire",
            Description = "Waypoint arrows and coordinate navigation.",
            Kind = SourceKind.Static, PrimaryFolderName = "TomTom",
            StaticUrl = "https://warperia.com/wp-content/uploads/2024/11/ww-wotlk-tomtom.zip"
        },
        new AddonRecord
        {
            Name = "GatherMate2", Category = "Popular Addons", Author = "Kagaro",
            Description = "Tracks herb, mining, and fishing nodes on your map.",
            Kind = SourceKind.Static, PrimaryFolderName = "GatherMate",
            StaticUrl = "https://warperia.com/wp-content/uploads/2024/11/ww-wotlk-gathermate-2.zip"
        },
        new AddonRecord
        {
            Name = "Leatrix Plus", Category = "Popular Addons", Author = "Leatrix",
            Description = "Quality-of-life UI tweaks and fixes.",
            Kind = SourceKind.Static, PrimaryFolderName = "Leatrix_Plus",
            StaticUrl = "https://warperia.com/wp-content/uploads/2024/12/addon-file-3321-675820e9080a6.zip"
        },
        new AddonRecord
        {
            Name = "Auctionator", Category = "Popular Addons", Author = "Zirco",
            Description = "Faster, simpler auction house searching and posting.",
            Kind = SourceKind.Static, PrimaryFolderName = "Auctionator",
            StaticUrl = "https://warperia.com/wp-content/uploads/2025/02/addon-file-1163-67a3b6365b275.zip"
        },

        // Ebonhold community addons - GitHub-hosted, updated frequently, tracked for updates as normal.
        new AddonRecord
        {
            Name = "Nexus", Category = "Ebonhold Addons", Kind = SourceKind.GitHub, RepoUrl = "Solkex/Nexus",
            Description = "Echo build automation, community builds, and DPS leaderboards."
        },
        new AddonRecord
        {
            Name = "EbonCompletionist", Category = "Ebonhold Addons", Kind = SourceKind.GitHub, RepoUrl = "Danielstov/EbonCompletionist",
            Description = "Tracks tomes, affixes, transmog, mounts & pets, with a leaderboard."
        },
        new AddonRecord
        {
            Name = "EbonClearance", Category = "Ebonhold Addons", Kind = SourceKind.GitHub, RepoUrl = "powerfulqa/EbonClearance",
            Description = "Auto-sells/keeps items by rarity and affix rules."
        },
        new AddonRecord
        {
            Name = "AutoDelete", Category = "Ebonhold Addons", Kind = SourceKind.GitHub, RepoUrl = "disarrayed/AutoDelete",
            Description = "Auto-deletes or sells junk from your bags."
        },
        new AddonRecord
        {
            Name = "AutoCallboard", Category = "Ebonhold Addons", Kind = SourceKind.GitHub, RepoUrl = "disarrayed/AutoCallboard",
            Description = "Rolls the Callboard automatically and stops when your quest appears."
        },
    };
}
