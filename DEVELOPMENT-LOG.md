# Development log

## 2026-12-13 · Windows stability and Disk Saver

- The Microsoft Store 3.6.0 build threw a null reference while opening Disk Saver settings. The settings form now checks that the agent supplied a settings panel, and agent discovery traces failures to register a settings provider.
- Windows recorded a separate access-denied crash when the Store build tried to save `MainWindow.ini` under ProgramData. The fork uses `%LOCALAPPDATA%\Polycode\NostalgicPlayer` for its settings and local data. The older data directory stays available for reference. Shutdown also tolerates repeated calls to dispose the media controls.
- Disk Saver clears old stream references during track changes, finalizes open exports during stop and shutdown, and returns file-creation errors through the playback error path.
- Fresh settings use a charcoal theme with green transport controls, progress indicators, and playlist highlights. The current module browser and compact playback controls use the same theme.
- The Windows client resolves its two Shell operations at runtime so it can build with the .NET SDK. The Actionamics project no longer references an unused Windows SDK DLL from a developer-specific path.

### Verification

- Built a self-contained Windows x64 package with .NET 11.
- Started and closed the player successfully with no Themes directory. Custom themes are now optional at startup.
- Exported a test module to 16-bit stereo PCM WAV at 44.1 kHz. The resulting 1,354,796-byte file had a matching RIFF length after the player closed with exit code 0.
- Opened the Disk Saver settings panel from Window → Agent settings → Disk Saver in the standalone player.
