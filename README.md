# Ebonhold Addon Updater

A minimal Windows app for keeping your [Project Ebonhold](https://ebonhold.online) (WoW 3.3.5a) addons up to date.

Point it at your `Interface\AddOns` folder once, then use **Check for Updates** / **Update All**
to pull the latest versions straight from GitHub (for Ebonhold's own community addons) or from
Warperia (for popular general addons like WeakAuras, Details!, GatherMate2, TomTom, Leatrix Plus,
and Auctionator).

## Download

Grab the latest build from the **[Releases](../../releases/latest)** page — no source, no build
tools, just the `.exe`. Windows SmartScreen may warn you the first time since it isn't
code-signed; click **More info → Run anyway**.

## Features

- Comes preloaded with a starter list of popular addons and Ebonhold's community addons
- Add any GitHub-hosted addon by pasting its repo URL
- Prefers a repo's tagged Releases; falls back to the latest commit if a repo never cuts one
- Detects addons you already have installed (even if you didn't install them through the app)
  instead of falsely offering to reinstall them
- Tries to auto-detect your WoW installation on first run
- Nothing runs in the background — it only checks/downloads when you click a button

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Windows.

```
dotnet build
dotnet run
```

To produce a standalone `.exe` (no .NET runtime required on the target machine):

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## License

Source-available for the Project Ebonhold community. No warranty.
