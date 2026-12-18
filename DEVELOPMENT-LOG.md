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

## 2026-12-13 · Playlist WAV export

- Added a WAV button next to the playlist controls. It exports the selection or the whole playlist when there is no selection.
- The exporter uses the tracker mixer and PCM WAV converter independently of live playback. Output is 44.1 kHz, 16-bit stereo. Each item uses its playlist subsong or the module default.
- The export can be cancelled, and existing WAV files are preserved through numbered filenames. Modules that do not end within 30 minutes of audio are reported as failed.
- Verified the new button exported two synthetic AHX files while normal playback was active. Both outputs had valid RIFF lengths, the expected PCM format, and non-silent samples.

## 2026-12-13 · MP3 playlist export

- The playlist Export button offers WAV and constant-bitrate MP3. MP3 defaults to 320 kbps and Joint Stereo, with bitrates from 64 to 320 kbps and a Stereo option.
- MP3 uses FFmpeg with libmp3lame on the Windows PATH. WAV still uses the built-in converter. Both keep existing output files.
- Checked MPEG frame headers for 320 kbps Joint Stereo and 192 kbps Stereo encodes of an AHX test render.
- Verified end-to-end from the Windows Export button with a synthetic AHX file. The resulting MP3 frame headers confirmed 320 kbps Joint Stereo.

## 2026-12-13 · Drag-and-drop playback

- Replacing the list by dropping audio files or playlists now respects the existing autoplay preference. Autoplay is off by default, so dropped items queue until Play is pressed.

## 2026-12-13 · Metadata filenames

- Added an optional Artist - Song Title naming mode for WAV and MP3. It uses module title and author, including tracker credits that the player already recognizes, and falls back to explicitly labeled credits in instrument or sample names. Missing titles fall back to the original filename.
- Seven filename checks passed, covering credit extraction, missing metadata, the opt-out, Windows filename safety, and Unicode truncation.

## 2026-12-13 · Playlist tabs and folder trees

- Added separate playlist tabs with New, Open, Save, and tab rename and close commands. Tabs are restored at startup when Remember list is enabled. Switching tabs stops the old playlist's playback.
- Importing a directory records the selected root and its relative subfolders. The folder tree can select tracks or a subtree. Grouped playlists use NPML v2; flat playlists still use NPML v1.
- Verified both NPML versions in a round-trip test. In the Windows UI, imported an AHX tree through Add directory, saved it, and reopened it in a separate tab with folders intact and playback stopped.

## 2026-12-13 · Playlist controls and Windows package layout

- Moved Open and Save into a top-level Playlists menu and put a single + immediately after the playlist tabs.
- Added a Windows package script. The ZIP root contains the native NostalgicPlayer.exe, README.txt, and the app directory. The native host launches the managed player and bundled runtime from app.
- Verified that + adds a tab before the add control and that the packaged executable opens a saved NPML folder tree through Playlists → Open.

## 2026-12-13 · Performance and retro themes

- Buffered 16-bit and 32-bit PCM writes. Tests produced identical 8-bit, 16-bit, and 32-bit bytes before and after the change. For 8,192 samples, 16-bit and 32-bit output use one stream write instead of 8,192. Two local 16 MiB writer runs went from 218 and 107 ms to 50 and 46 ms. This measures the WAV writer rather than the whole export.
- Playlist folders use indexed lookup and create nested Windows tree rows on expansion. Verified selection includes descendants of collapsed folders and that expansion reveals nested rows.
- Added Commodore 64, Amiga, and ZX Spectrum palettes with dark and light variants. Moon and sun caption controls keep the active platform palette and save the selected variant immediately. Verified Amiga Light survived a restart after switching from Amiga Dark.
- Added a repeatable Windows Release build and ZIP validation workflow. The package checks require a native x64 GUI launcher at the ZIP root and keep the runtime and agents in app. AGENTS.md records what to measure and verify before publishing.

## 2026-12-13 · Pixel themes and menu-row mode controls

- Moved moon and sun to the right end of the File, Playlists, Window, and Help row. The mode still applies to the selected platform palette and is saved immediately.
- Bundled Silkscreen, Pixelify Sans, and VT323 for Commodore 64, Amiga, and ZX Spectrum respectively. The ZIP includes their OFL notices. Fonts are private to the player. Menu widths follow the rendered font.
- Added original 8×8 character-cell glyphs and violet, cyan, gold, and coral accents to the C64 controls. Images use the existing theme image cache. The tracker display remains future work, with [SIDAMP](https://play.google.com/store/apps/details?id=org.garageapps.android.sidamp&hl=en) as a reference.
- Verified the native Windows ZIP, bundled fonts and notices, C64 text and glyphs at minimum width, and light/dark switching through the new menu-row icons. Restored the existing theme after the test.

## 2026-12-13 · TrackerAmp repository rename and metadata plan

- Renamed the GitHub fork to `TrackerAmp`. The project began as a fork of NostalgicPlayer and will credit the upstream project and its contributors.
- Metadata lookup will use filenames and folder names as clues for artist, track title, competition, and source game alongside embedded credits and corroborating archive records.
- The Album field can use the verified source game title, demo or intro title, or competition name, as appropriate to the track's release.
- File organization will be opt-in and will preserve original module filenames. These metadata and organizer changes are planned.

## 2026-12-13 · TrackerAmp Windows Preview 1

- Renamed the Windows launcher, product metadata and visible app name to TrackerAmp. The managed assembly and settings directory retain their existing names for compatibility.
- Built the self-contained Windows x64 ZIP and verified the native launcher, ZIP layout, runtime and bundled agents. This naming change adds no work to playback or export loops.
- Ran a smoke harness against the packaged player. A synthetic AHX and Space Traveller 2 (MOD) exported to valid WAV with non-silent PCM. Rob Hubbard’s Commando (SID, from HVSC) rendered 49,152 non-silent PCM frames through the player mixer. Both SID export attempts timed out, so SID WAV export remains unverified. The launcher process started, but the hidden smoke run did not verify the desktop window or graceful shutdown.

## 2026-12-13 · SID export and MP3 filenames

- Bound SID export by rendered PCM frames using the selected subtune's known length, or three minutes when a length is unavailable. The exporter identifies the dynamically loaded SID engine by its stable agent ID. The loop retains its existing block size, and the final read uses only the remaining frames.
- MP3 exports use Artist - Song name when embedded or instrument/sample credits identify the artist. WAV keeps its own opt-in naming checkbox. Archive lookups remain planned.
- Verified the self-contained Windows x64 package. Opened its root TrackerAmp.exe, exported one WAV from Rob Hubbard’s Commando SID through the desktop UI, dismissed the success dialog, and closed using the window X. The fallback WAV was 180 seconds of non-silent stereo 16-bit PCM at 44.1 kHz. A separate three-second song-length fixture produced a matching WAV and a 320 kbps Rob Hubbard - Commando.mp3. The known-length export took about 16 seconds including harness startup.

## 2026-12-14 · MP3 artist and title tags

- Resolve the export filename and embedded MP3 artist and title from the same metadata. Embedded author and title take precedence, with labeled instrument and sample credits used for missing fields. Missing tags are left blank. Credits are resolved once per track before rendering.
- The Release build completed with zero warnings and errors. Exported Rob Hubbard - Commando.mp3 from SID and used ffprobe to verify both ID3 values. The published Preview 1 archive predates this change.

## 2026-12-14 · Optional archive metadata for MP3

- A private Demozoo key file enables title searches during MP3 export. TrackerAmp checks artist credits locally against an embedded credit or parent-folder clue, accepts a unique music match, and keeps embedded credits on conflicts. Queries have a five-second timeout and failed or ambiguous lookups fall back to local metadata.
- Album uses a labeled source credit when available, otherwise a unique Demozoo soundtrack appearance such as a game or demo, or an unambiguous competition. A Demozoo release year goes into the MP3 date tag. See Documentation/TrackerAmp-Demozoo.example.txt for credential setup.
- Built the Release client with zero warnings and errors. A fixture-backed HTTP test checked game and competition album matching, rejection of duplicate and unrelated records, and service failure. An actual SID-to-MP3 export using fixture metadata passed artist, title, album and date checks with ffprobe. Live authenticated lookup awaits a user-supplied key.

## 2026-12-14 · ZXAYEMUL playback

- Added signature-based playback of ZXAYEMUL `.ay` and `.emul` files through the sample player. The decoder uses FFmpeg with libgme on PATH, renders the file's declared starting tune to seekable temporary stereo PCM, and uses the declared duration or a 150-second limit if the duration is absent. Subtune switching is unavailable.
- Verified that TrackerAmp's loader accepts all five Kohina fixtures. The agent produced non-silent stereo audio and reproduced the same samples after seeking back to the start. Loading and independently decoding the five files took 8.45 seconds total on the test PC.

## 2026-12-14 · Delete selected playlist tracks

- Delete runs the existing Remove action when the playlist list has focus. It also removes a selected track in the folder tree. Delete on a folder leaves its entries in place. The shortcut keeps its existing Eject behavior outside the playlist.
- Validated the Windows x64 package and started its root executable. Tested the keyboard route with single, multiple, and empty selections, as well as a track and a folder in the tree. Verified that the source files still existed after removal.

## 2026-12-18 · Startup wordmark and Ron Klaren playback checks

- Centered the exact lowercase `tramp.` wordmark in the splash window and gave loading progress its own row. Verified the initialized Windows form at its actual 338 × 170 client size and checked that progress updated without clipping or overlap.
- Validated the local TrackerAmp-Tramp-Verified-Windows-x64.zip package. The packaged decoder exported non-silent RIFF WAV files from Battle Squadron - Intro And Title.rk and The Plague - Ingame.rk, extracted from the upstream Ron Klaren ZIP.
- Both original CustomMade .cm files still report an unknown module format. They lack the Amiga hunk header and Ron Klaren sound-module marker expected by the native decoder. The verified .rk copies are stored alongside the originals for playback.

## Playlist Play and looped MP3 exports

- Play now starts the selected playlist track or the first track in the active playlist after a drop. Play resumes a paused current track. File → Open continues to use the file picker.
- Short SID exports and loops reported by the native HivelyTracker, ModTracker and Xmp players render for 180 seconds before a five-second MP3 fade. The exporter continues from the player's loop position and limits the final read to the required frame count.
- Verified the packaged form using file-drop and click events. The dropped MOD queued without autoplay, then Play started the same item. Looping MOD, AHX and SID MP3s were 185 seconds. The MOD fade measured roughly −17 dB before the fade and −49 dB near its end. An explicit ProTracker stop ended the MP3 at about two seconds, and a WAV export from the looping MOD remained about two seconds.

Published the verified Windows x64 package as TrackerAmp Preview 2. The root executable opened and closed during the release check.

## MP3 export timing controls

- Added editable loop length and fade time to the MP3 export dialog, with defaults of 180 and 5 seconds. A fade of zero disables fading. The timing settings apply to the current export batch.
- Validated the Windows package and tested the dialog defaults and timing values. A looping MOD exported at nine seconds with a seven-second loop target and a two-second fade, and at seven seconds with the fade disabled. The two-second fade measured a drop from about −17 dB to −39 dB near its end.

## TrackerAmp Preview 3 · MP3 loop length and fade time

- Looping MP3s fade after the later of the selected loop length and the reported track duration, subject to the 30-minute render limit before the fade. Defaults are 180 seconds before a five-second fade. Finite tracks use their normal ending.
- Tested the exact Windows package and dialog. The short loop exported at 185 seconds and the 192-second loop at 197 seconds. The long loop retained its level through 191.8 seconds and faded afterward. A finite ProTracker track exported at 2.02 seconds. The packaged executable opened and closed normally.

## Playlist metadata sorting, theme toggle, and remembered MP3 timing

- Playlists → Sort and the playlist sort button offer artist, album, platform, format, alphabetical order, and shuffle. Metadata comes from local files and recognized formats. Missing sort keys go last. Playlists → Save writes the active tab in its displayed list order.
- The menu bar has one color-mode button. Its sun or moon represents the mode it will switch to, and existing theme settings preserve the choice.
- The MP3 dialog restores the last timing settings used to start an export. Fresh settings default to 180 seconds and a five-second fade. Restart verification restored a custom loop length and a zero-second fade.
- Verified metadata sorting with MOD, AHX, and SID fixtures, checked the saved NPML order, and tested the theme toggle in both directions.
