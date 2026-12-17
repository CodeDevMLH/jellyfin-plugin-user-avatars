# Jellyfin User Avatars Enhanced Plugin

**User Avatars Enhanced** is a plugin for Jellyfin that adds an avatar selector modal directly to the user profile page on Jellyfin Web, allowing users to search, filter, and choose from a server-wide avatar catalog or upload custom profile pictures.

This plugin is inspired by [cedev-1/Jellyfin-Plugin-GetAvatar](https://github.com/cedev-1/Jellyfin-Plugin-GetAvatar).

![logo](https://raw.githubusercontent.com/CodeDevMLH/jellyfin-plugin-user-avatars/refs/heads/main/logo.png)

<p align="center">
  <a href="https://jellyfin.org"><img src="https://img.shields.io/badge/Jellyfin-10.11.x%20%7C%2012.x-00a4dc?logo=jellyfin&logoColor=white" alt="Jellyfin" /></a>
  <a href="https://dotnet.microsoft.com"><img src="https://img.shields.io/badge/.NET-9.0-512bd4?logo=dotnet&logoColor=white" alt=".NET 9.0" /></a>
  <a href="./LICENSE"><img src="https://img.shields.io/badge/License-MIT-yellow.svg" alt="License: MIT" /></a>
  <a href="https://github.com/CodeDevMLH"><img src="https://img.shields.io/badge/Author-CodeDevMLH-purple.svg" alt="Author" /></a>
</p>

---

## Table of Contents
- [Jellyfin User Avatars Enhanced Plugin](#jellyfin-user-avatars-enhanced-plugin)
  - [Table of Contents](#table-of-contents)
  - [Overview](#overview)
  - [Features](#features)
  - [Installation](#installation)
  - [Client Compatibility](#client-compatibility)
  - [Configuration](#configuration)
    - [General Settings](#general-settings)
    - [Installed Avatars \& Management](#installed-avatars--management)
    - [Online Avatar Packs](#online-avatar-packs)
  - [Smart Name Resolution \& Custom Overrides](#smart-name-resolution--custom-overrides)
    - [Custom Name Overrides](#custom-name-overrides)
  - [Image Sources \& Attribution](#image-sources--attribution)
  - [Build The Plugin By Yourself](#build-the-plugin-by-yourself)
  - [Troubleshooting](#troubleshooting)
    - [Avatar Modal Not Showing](#avatar-modal-not-showing)
    - [Docker Permission Issues](#docker-permission-issues)
  - [Uninstall](#uninstall)
  - [Credits](#credits)
  - [Contributing](#contributing)
  - [License](#license)

---

## Overview

**User Avatars Enhanced** adds an interactive multilingual **"Choose Avatar"** modal directly to the user profile settings, giving your users access to a server-wide avatar catalog with a search, category filtering, a random avatar picker, and optional user upload capabilities.

Administrators gain full control through a dashboard with 1-click community avatar pack downloads, automatic character name resolution, duplicate detection, and role-based upload security.

| **Avatar Selector Modal (Desktop)** | **Avatar Selector Modal (Mobile)** |
|:---:|:---:|
| ![Avatar Selector Modal Desktop](https://github.com/user-attachments/assets/a209d0ce-c5b6-4ced-834f-4a0df5d71622) | ![Choose Avatar Modal Mobile](https://github.com/user-attachments/assets/9d9943b8-7720-46b2-9b95-202e9a3ec147) |


## Features

- **Profile Modal**: Integrates a "Choose Avatar" button into the standard Jellyfin user profile page.
- **Smart Character & Franchise Search**: Community avatar packs (Disney+, Netflix, Paramount+, Prime Video, PlayStation, Xbox, Steam, etc.) often use cryptic or numbered filenames (e.g. `dp-1`, `pp-12`, `pv-67`, `Steam-34`). User Avatars maps them to friendly character, game, and show names (e.g. `The Mandalorian (Star Wars) [dp-1]`, `Samurai V (Cyberpunk 2077) [Steam-34]`), allowing users to find their favorite character or franchise instantly.
- **Category Filter Pills**: Quickly jump between categories like Disney+, Netflix, Paramount+, Prime Video, PlayStation, Xbox One, Steam, Sonny Angels, and custom categories.
- **Random Avatar Generator**: A shuffle button with smooth animations to pick a random avatar from the current selection.
- **Single Image & ZIP Archive Upload**:
  - Supports `.png`, `.jpg`, `.jpeg`, `.webp`, and `.gif`.
  - Supports **`.zip` archive uploads**: Automatically unpacks images and turns directory names into avatar categories (e.g. `Marvel/ironman.png` &rarr; Category: `Marvel`).
- **Duplicate Detection & Deduplication**:
  - Compares image contents using fast hash checking during import to prevent duplicate entries.
  - Includes a **Clean Duplicates** tool in the admin panel to safely remove identical files.
- **Role-Based Upload Security**:
  - By default, only server administrators can upload avatars or install packs.
  - Optional toggle to allow regular users to upload avatars for their own profiles.
- **1-Click Community Pack Downloader**:
  - Download curated community packs directly from GitHub.
- **Auto-Assign on User Creation**:
  - Automatically assigns a random avatar from the installed pool to new users who don't have a profile picture yet.
- **Multi-Language Support (i18n)**:
  - English, German, French, Spanish, and Italian with automatic language detection.

## Installation
This plugin is based on Jellyfin Version `10.11.x`

1. Open your **Jellyfin Dashboard**.
2. Navigate to **Plugins** > **Repositories**.
3. Click the **+** button to add a new repository.
4. Enter a name for the repo and paste the following URL:
   ```text
   https://raw.githubusercontent.com/CodeDevMLH/jellyfin-plugin-manifest/refs/heads/main/manifest.json
   ```

5. Click **Save**.
6. Go to the **Catalog** tab.
7. Find **User Avatars** (Under **User Management**) and install it.
8. **Restart your Jellyfin server.**
9. **Refresh your browser** (`Ctrl+F5`) to load the new interface elements.

## Client Compatibility

Because this plugin relies on injecting JavaScript and CSS into the web interface, it works on clients that use the web wrapper.

| Client Platform | Status | Notes |
| :--- | :---: | :--- |
| **Web Browsers** (Firefox, Chrome, Edge, Safari) | ✅ | Direct JS/CSS injection |
| **Jellyfin Media Player** (Windows/Linux/macOS) | ✅ | Uses Jellyfin Web |
| **Android App** | ✅ | Uses a web wrapper |
| **iOS App** | ✅ | Uses a web wrapper |
| **Android TV / Fire TV** | ❌ | **Not supported.** Uses a native Java/Kotlin UI. |
| **Tizen OS** | ❌ | **Not supported.** Uses a native UI. |
| **Roku** | ❌ | **Not supported.** Uses a native UI. |
| **Swiftfin** (iOS/tvOS) | ❌ | **Not supported.** Uses a native Swift UI. |
| **Kodi** (via Jellyfin Addon) | ❌ | **Not supported.** Uses Kodi's native skinning engine. |

## Configuration

Configure the plugin via **Dashboard** > **Plugins** > **User Avatars**.

### General Settings
- **Enable User Avatars**: Master switch to toggle the avatar selector feature server-wide on/off.
- **Auto-Assign Avatars**: Automatically pick a random avatar for new users upon registration.
- **Allow User Uploads**: Enable or disable avatar uploads for non-admin users.

### Installed Avatars & Management
- **Drag & Drop Upload Zone**: Upload single images or entire ZIP collections with automatic category mapping.
- **Search & Filter**: Search existing avatars in real-time or filter by category.
- **Clean Duplicates**: Scan and remove duplicate image files to save disk space.
- **Auto-Name**: Re-run the character and franchise name resolver against all currently installed avatars.
- **Rename / Delete Category**: Rename or delete entire avatar categories from the toolbar.
- **Bulk Selection**: Select multiple avatars (with clickable selection counter / cancel selection) and delete them at once.

### Online Avatar Packs
Browse and install curated community avatar collections with a single click:
- **Disney Plus**: Iconic Disney, Pixar, Marvel, and Star Wars character icons.
- **Netflix**: Avatars and characters from popular Netflix series, movies, and originals.
- **Paramount Plus**: Characters from Paramount+, Showtime, and Nickelodeon franchises.
- **Prime Video**: Profile icons from Amazon Originals and blockbuster titles.
- **Xbox One**: Classic and modern Xbox gamerpics.
- **PlayStation**: Official PSN profile avatars and gaming art.
- **Steam**: Curated animated profile pictures and game avatars from Steam.
- **Sonny Angels**: High-resolution mini figure avatar collection.

## Smart Name Resolution & Custom Overrides

Community avatar packs usually number their files sequentially (e.g. `pp-1` through `pp-138`, `pv-1` through `pv-257`). User Avatars includes a built-in resolver with over **8,500 mappings** that translate these IDs into recognizable names:

| Pack ID | File Name | Resolved Friendly Name |
| :--- | :--- | :--- |
| `dp-111` | `dp-111.png` | **Darth Vader (Star Wars) [dp-111]** |
| `dp-122` | `dp-122.png` | **Spider-Man (Marvel) [dp-122]** |
| `nf-67` | `nf-67.png` | **Max Mayfield (Stranger Things) [nf-67]** |
| `pv-101` | `pv-101.png` | **Homelander (The Boys) [pv-101]** |
| `pp-29` | `pp-29.png` | **Plankton (SpongeBob) [pp-29]** |
| `Steam-635` | `Steam-635.gif` | **Geralt of Rivia (The Witcher 3) [Steam-635]** |
| `playstation-259` | `playstation-259.png` | **Astro Bot (Playstation) [playstation-259]** |

### Custom Name Overrides
You can customize or add your own avatar names by placing an `avatar_names.json` file into your plugin configuration folder:
```text
<Jellyfin-Config>/plugins/configurations/UserAvatars/avatar_names.json
```
Format:
```json
{
  "my-custom-avatar": "Captain America (Avengers)",
  "custom-id-42": "Geralt of Rivia (The Witcher)"
}
```
Any custom mapping provided in this file will automatically take precedence over the built-in database.

## Image Sources & Attribution

The community avatar packs made available through the 1-Click Installer and metadata resolution are curated from dedicated community efforts:

- **[cedev-1 / jellyfin-avatars](https://github.com/cedev-1/jellyfin-avatars)**: Avatar pack archives and distribution for Jellyfin.
- **[BobHasNoSoul / jellyfin-avatars](https://github.com/BobHasNoSoul/jellyfin-avatars)**: Original avatar asset extraction, collection structures, and inspiration.
- **[kalibrado / jf-avatars](https://github.com/kalibrado/jf-avatars)** & **[jf-avatars-images](https://github.com/kalibrado/jf-avatars-images)**: Comprehensive avatar categorization, metadata, and image resolution references.

> [!NOTE]
> **Trademarks & Copyright Notice**: All character names, logos, artwork, and trademarks (including Disney+, Pixar, Marvel, Star Wars, Netflix, Paramount+, Amazon Prime Video, PlayStation / Sony Interactive Entertainment, Xbox / Microsoft, Valve / Steam, and Dreams Inc.) remain the sole property of their respective copyright holders. These packs and mappings are provided solely for non-commercial, personal customization on private Jellyfin media servers under fair use principles.

## Build The Plugin By Yourself

If you want to build the plugin yourself:

1.  Clone the repository
2.  Ensure you have the .NET SDK 9.0 installed.
3.  Run the build command:
    ```powershell
    dotnet build Jellyfin.Plugin.UserAvatars/Jellyfin.Plugin.UserAvatars.csproj --configuration Release --output bin/Publish
    ```
4.  The compiled DLL and resources will be in `bin/Publish`.

## Troubleshooting

### Avatar Modal Not Showing
1. **Verify plugin installation**:
   - Check that the plugin appears in the Jellyfin admin panel.
   - Ensure that the plugin is enabled and active.
2. **Clear browser cache**:
   - Force refresh browser (`Ctrl+F5`).
   - Clear Jellyfin web client cache if older cached scripts remain.

### Docker Permission Issues
If you encounter `Unauthorized access when attempting to inject script into index.html` in the Jellyfin log or similar permission errors in Docker:

**Option 1: Use File Transformation Plugin (Recommended)**

Studio Hubs Enhanced automatically detects and uses the [File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation) plugin if it's installed. This eliminates permission issues by transforming content at runtime without modifying files on disk.

**Installation Steps:**
1. Install the File Transformation plugin from the Jellyfin plugin catalog.
2. Restart Jellyfin.
3. Studio Hubs Enhanced will automatically detect and use it (no configuration needed).
4. Check logs to confirm: Look for `File transformations registered successfully.`

**Benefits:**
- No file permission issues in Docker environments
- Works with read-only web directories
- Survives Jellyfin updates without re-injection
- No manual file modifications required

**Option 2: Fix File Permissions**
```bash
# Find the actual index.html location
docker exec -it jellyfin find / -name index.html

# Fix ownership (replace 'jellyfin' with your container name and adjust user:group if needed)
docker exec -it --user root jellyfin chown jellyfin:jellyfin /jellyfin/jellyfin-web/index.html

# Restart container
docker restart jellyfin
```

**Option 3: Manual Volume Mapping**
```bash
# Extract index.html from container
docker cp jellyfin:/jellyfin/jellyfin-web/index.html /path/to/jellyfin/config/index.html

# Add to docker-compose.yml volumes section:
volumes:
  - /path/to/jellyfin/config/index.html:/jellyfin/jellyfin-web/index.html
```

## Uninstall

To cleanly uninstall the plugin and ensure all injected scripts (Direct Injection or File Transformation) are removed from the Jellyfin web interface:

1. Go to the **Plugin Settings** of User Avatars.
2. Uncheck **Enable User Avatars**.
3. Click **Save**. This triggers the cleanup of the `index.html` file or unregisters the file transformation.
4. Restart Jellyfin to ensure all changes take effect.
5. Go to **Dashboard** > **Plugins**.
6. Select **Uninstall** from the menu of the User Avatars plugin.
7. Restart Jellyfin again.

## Credits

- **[cedev-1 / Jellyfin-Plugin-GetAvatar](https://github.com/cedev-1/Jellyfin-Plugin-GetAvatar)** – The foundational concept for selecting avatars within Jellyfin.
- **[BobHasNoSoul / jellyfin-avatars](https://github.com/BobHasNoSoul/jellyfin-avatars)** – Original avatar collection, asset extraction, and community inspiration.
- **[IAmParadox27 / jellyfin-plugin-file-transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation)** – Optional runtime `index.html` transformation for read-only Docker setups.

## Contributing

Feel free to contribute to this project by creating pull requests or reporting issues.

> [!NOTE]
> **Guidelines for Pull Requests:** Please do **not** change version numbers in `manifest.json` or `.csproj` files in your Pull Requests. New releases and version updates are created exclusively by the repository maintainers.
