# WindowWise

[한국어](README.md) · **English**

**A Windows desktop utility for clipboard history, audio presets, download organization, and file sharing.**

WindowWise is a WPF app that helps you find copied text and links, save audio settings as presets, and organize your Downloads folder. WindowWise Drop also lets you share files with other devices.

`Windows` · `C#` · `WPF` · `.NET 10` · `SQLite` · `NAudio`

> WindowWise is under active development.

## Features

### Smart Clipboard

- **Text and link history.** WindowWise detects clipboard changes and saves them to SQLite. Copying the same text or link again updates the time and source of its existing entry.
- **Search and filters.** Search by content, type, category, or source app. Narrow the list with the All, Favorites, Links, and Text filters.
- **Manage history.** Use **Click to copy** on any card to copy its content again. You can favorite or delete individual items. Clearing the history keeps your favorites.
- **Categories.** Select **Add to Category** on a card to organize it. The left pane shows category names and item counts. The right pane shows the selected category's contents, with options to copy or remove items.
- **Source details.** Entries show the app you copied from and the source URL when available.
- **Sensitive content detection.** WindowWise checks for signals such as password fields, API keys, tokens, and verification codes. The protection log lets you block an item, keep it protected, or treat it as a regular entry.

### Window Audio Manager

- **Output devices.** See the current default output device, the names and status of other output devices, and device changes.
- **Volume controls.** Adjust the default output device and individual device volumes with sliders.
- **Presets.** Save device volumes and the default output device. You can edit, overwrite, apply, or delete a preset. Changes to the Windows default output device target the Multimedia role.
- **Global shortcuts.** The first nine presets use `Ctrl + Alt + 1` through `Ctrl + Alt + 9`.
- **Device change notification.** A brief overlay appears near the bottom of the screen when the default output device changes.

### Smart Download File Manager

- **Batch moves.** Open **Download Manager** from the sidebar or Overview. Check individual files or use **Select all**, then move them to an existing folder or create a new one.
- **Automatic move rules.** Set text that a file name must contain and choose a destination folder. You can add, edit, delete, enable, or pause rules. The first enabled rule that matches a new file applies while WindowWise is running.
- **Existing downloads and progress.** Select **Apply to existing files** to confirm the destination and the number of matching files before moving them. Download Manager shows progress and the number of files moved or skipped for both automatic moves and rules applied to existing downloads. Moving a single file automatically shows **1/1 file moved**.
- **File protection.** Temporary downloads and files in use are skipped. If the destination already contains a file with the same name, WindowWise keeps both files in their current locations. **Undo last move** restores the most recent batch moved during the current session.

### WindowWise Drop

- **Local sharing.** Send and receive files with devices on the same network.
- **Remote sharing.** Sign in, share a room code, and transfer files over a WebRTC DataChannel. Cloudflare TURN relays the transfer when a direct connection is unavailable. [Remote sharing and connection checks](docs/webrtc-datachannel.md)

### Overview and system tray

Overview shows the local time and opens each tool. Every time you click the window's **X**, WindowWise explains that the app will keep running in the system tray. Choose **Hide window** to keep clipboard history, audio shortcuts, and automatic download moves running in the background.

Double-click the tray icon or right-click it and select **Open** to reopen the window. To quit WindowWise completely, select **Exit** from the same menu.

## Getting started

### Display language

Use the **한국어 / English** selector in the top-right corner to change the display language for Overview, Smart Clipboard, Audio Manager, Download Manager, local and remote sharing, the account menu, and the sign-in window. Drop's language selector uses the same setting. Open screens and progress messages update immediately while existing connections stay active. File names, email addresses, clipboard content, and the names and rule conditions you enter appear as entered.

The selected language is stored in `%LOCALAPPDATA%\WindowWise\language.json` and restored on the next launch. The default language is English. Shared translations live in `src/WindowWise.App/Localization/App.en.json` and `App.ko.json`. Remote transfer status and error messages use the existing `RemoteSharing.*.json` catalogs.

WindowWise passes the selected language to Auth0 as `ui_locales`. To localize the Auth0 browser sign-in screen, enable English (`en`) and Korean (`ko`) in the [Auth0 tenant's supported languages](https://auth0.com/docs/customize/internationalization-and-localization/universal-login-internationalization). Google's own sign-in screen follows Google's language settings.

### Development requirements

- Windows
- The .NET 10 SDK. `global.json` specifies `10.0.100` and also allows later stable .NET 10 feature bands.
- For Visual Studio, a version that supports .NET 10 and `.slnx`, with the **.NET desktop development** workload.

### Build and run

Build and run the Windows desktop project from the repository root.

```powershell
dotnet build .\src\WindowWise.App\WindowWise.App.csproj
dotnet run --project .\src\WindowWise.App\WindowWise.App.csproj
```

In Visual Studio, open `WindowWise.slnx` and set `WindowWise.App` as the startup project. Building the full solution also requires the .NET MAUI workload and Android SDK for `WindowWise.Mobile`.

The shared build configuration puts outputs in `artifacts/bin/` and intermediate files in `artifacts/obj/`.

### Run the signaling server with Docker

Install Docker Desktop on the server PC and start the Linux container engine. Docker runs `WindowWise.Signaling`, and each user runs the Windows app on their own PC.

Create `.env.server` in the repository root and add the server's Cloudflare credentials.

```dotenv
CLOUDFLARE_TURN_KEY_ID=YOUR_TURN_KEY_ID
CLOUDFLARE_TURN_API_TOKEN=YOUR_CLOUDFLARE_API_TOKEN
```

`.env.server` contains plaintext credentials. Keep it on the server PC. `.gitignore` and `.dockerignore` exclude it from Git and Docker image builds. Compose passes the values to the container at startup through `env_file`.

In the same directory, create `.env.tunnel` and add the named tunnel's token. This file is also excluded from Git and Docker image builds.

```dotenv
TUNNEL_TOKEN=YOUR_TUNNEL_TOKEN
```

| File | Purpose |
| --- | --- |
| `src/WindowWise.Signaling/Dockerfile` | Builds the server with the .NET 10 SDK and runs the DLL in the ASP.NET Core runtime image |
| `compose.yaml` | Builds the server, loads `.env.server` and `.env.tunnel`, and starts the server and tunnel |
| `.dockerignore` | Excludes credentials and local build outputs from the Docker build |

Stop any existing process serving on port 5047, then run these commands from the repository root.

```powershell
docker version
docker compose up -d --build
docker compose ps
docker compose logs --tail 30 signaling
docker compose logs --tail 30 cloudflared
curl.exe -i http://localhost:5047/me
curl.exe -i https://drop.datbl.com/me
```

`docker version` should show both Client and Server. A `401 Unauthorized` response from `/me` confirms that the request reached an endpoint that requires authentication. Check account sign-in and TURN relay separately.

The container listens on `http://0.0.0.0:5047`. The `127.0.0.1:5047:5047` port mapping makes it available at `http://localhost:5047` on the server PC. Once the containers exist, you can start and stop the `windowwise` project in Docker Desktop. After changing the code or `.env.server`, run `docker compose up -d --build` again.

To start Docker when you sign in to Windows, enable **Start Docker Desktop when you sign in**. Compose configures both the server and tunnel with `restart: unless-stopped`.

A service you manually stop stays stopped the next time Docker starts. Start it manually when you need it again.

| Symptom | What to check |
| --- | --- |
| The `dockerDesktopLinuxEngine` pipe is missing | Start Docker Desktop and wait for the Linux engine |
| `COPY requires at least two arguments` | Check for the space before the destination in `COPY --from=build /app/publish .` |
| Docker cannot pull `docker.io/library/build:latest` | Check that `AS build` in the first stage matches `COPY --from=build` |
| Port 5047 is already in use | Stop the existing signaling server or container using it |
| Local `/me` returns `401`, but the public address intermittently returns `502` | Check the connectors attached to the Cloudflare tunnel. If a Windows host connector is running alongside the Docker connector and cannot reach `signaling:5047` inside Docker, stop that Windows connector. |

The public address is `drop.datbl.com`, and the named Cloudflare Tunnel routes it to `http://signaling:5047`. Inside a container, `127.0.0.1` refers to that container. The server trusts forwarded HTTPS information from the tunnel container configured in `ReverseProxy__Address`.

The app uses `https://drop.datbl.com/me` for sign-in verification and `wss://drop.datbl.com/signal` for room connections by default. When the server and tunnel are running, sign in on both devices and share the room code. If you set a development environment override, clear it or point it to the intended server. [Cloudflare TURN setup](docs/cloudflare-turn-setup.md)

## Common tasks

### Reuse clipboard history

1. Copy text or a link while WindowWise is running.
2. Search or filter your history in **Smart Clipboard**.
3. Select **Click to copy** on an item to reuse it. Favorite items you need often.
4. Use **Add to Category** to group related items. Review flagged items in the protection log.

### Organize downloads

1. Open **Download Manager** from Overview or the sidebar. It lists files in the root of your Windows Downloads folder.
2. Check files individually or use **Select all**, then click **Move selected**. Choose or create the destination in the folder picker.
3. Select **Add rule** for repeat moves. For example, send PDFs and Excel files whose names contain `invoice` to a **Receipts** folder. Save with **Enable automatic moves** checked to move future matching downloads.
4. To use the same rule on files you already have, select it and click **Apply to existing files**. Check the file count and destination in the preview, then start the move.

### Use audio presets

1. Adjust device volumes in **Window Audio Manager**. To save a default output device, first select it in Windows.
2. Enter a name in **Volume Presets** and click **Save**.
3. Select **Apply** on a saved preset to restore its volumes and default output device. Selecting **Save** on an existing preset overwrites it with the current configuration.
4. Apply registered presets with `Ctrl + Alt + number`. Windows may reject registration if another app already uses the shortcut.

Preset changes currently leave existing shortcut registrations in place. Restart WindowWise after changes such as deleting a preset to refresh the mappings.

## Data storage and protection

Clipboard history, category rules, and audio presets are stored in a per-user local database.

```text
%LOCALAPPDATA%\WindowWise\windowwise.db
```

Download move rules are stored in `%LOCALAPPDATA%\WindowWise\download-rules.json`. Rules run on your PC, and files are kept in their selected destination folders.

| Detection result | Behavior |
| --- | --- |
| High confidence (`High`) | Clears the system clipboard and records a blocked placeholder and the reason |
| Needs review (`Possible`) | Saves the original content and flags it for review. You can block it, keep it protected, or treat it as a regular entry. |
| No detection (`None`) | Saves the content as a regular entry |

Detection uses patterns and source context, so it can miss sensitive content or flag ordinary content. Protection labels describe review status. The database currently stores ordinary entries and originals flagged for review in plaintext.

## Technology

| Area | Components |
| --- | --- |
| Desktop UI | C#, WPF, XAML, shared themes and reusable controls |
| View state | Audio view models, clipboard collection bindings, and UI event handlers |
| Local storage | Microsoft.Data.Sqlite and local JSON for download rules and display language |
| Audio | NAudio and Windows Core Audio for default output device control |
| Windows integration | Clipboard change messages, source information, global shortcuts, and Downloads folder monitoring |
| System tray | Windows Forms `NotifyIcon` |
| File sharing | Auth0 sign-in, ASP.NET Core WebSocket signaling, WebRTC DataChannel, Cloudflare Tunnel, and TURN |

## Project structure

```text
WindowWise/
├── src/WindowWise.App/
│   ├── App.xaml / App.xaml.cs  Startup, shutdown, service wiring, and shortcut registration
│   ├── Views/                 Overview, clipboard, audio, Download Manager, and Drop
│   ├── ViewModels/            Audio Manager view state
│   ├── Models/                Clipboard, category, audio, and signaling models
│   ├── Services/              Clipboard, audio, download organization, tray, and file sharing
│   ├── Controls/              Reusable feature cards
│   ├── Themes/                Shared colors and styles
│   └── Assets/                App icons
├── src/WindowWise.Signaling/  Account verification, remote room signaling, and TURN credentials
├── src/WindowWise.Mobile/     WindowWise Drop for Android
├── tests/                    Clipboard, audio, transport, and WPF UI tests
├── docs/                     Design and development documentation
├── Directory.Build.props     Shared build settings and output paths
├── global.json               .NET SDK version requirement
└── WindowWise.slnx            Solution
```

The desktop app uses `Views/MainWindow.xaml`. The older `MainWindow.xaml` and code-behind in the project root are excluded from the build.

## Development status

| Area | Status |
| --- | --- |
| Smart Clipboard | History, search, favorites, categories, and sensitive content handling |
| Window Audio Manager | Device display, volume controls, presets, shortcuts, and change notifications |
| Download Manager | Multi-select, batch moves, name-based automatic moves, progress, and undo |
| Overview and tray | Tool navigation, close-to-tray notice, and app exit |
| Remote sharing | Direct P2P connections, receiver approval, chunked file transfers, progress, cancellation, SHA-256 verification, and Korean and English UI |
| Deployment and automation | Docker signaling server and automated tests are in place. The Windows installer is pending. |

Open work includes refreshing shortcuts when presets change, aligning clipboard retention limits, checking audio behavior across devices, and packaging the app for distribution. The clipboard service keeps up to 1,000 ordinary items in memory. The repository retains up to 300 ordinary items, and startup loads at most 300 items.

### Download Manager and UI checks

Run these from the repository root to check Download Manager behavior and English and Korean UI text.

```powershell
dotnet run --project .\tests\WindowWise.RemoteUiTests\WindowWise.RemoteUiTests.csproj --configuration Release -- --downloads-only
dotnet run --project .\tests\WindowWise.RemoteUiTests\WindowWise.RemoteUiTests.csproj --configuration Release --no-build -- --app-language-only
```

### Design documentation

- [Architecture principles](docs/architecture.md)
- [Initial development roadmap](docs/roadmap.md)
- [Initial Visual Studio setup](docs/visual-studio-setup.md)
- [WebRTC DataChannel usage and integration checks](docs/webrtc-datachannel.md)
