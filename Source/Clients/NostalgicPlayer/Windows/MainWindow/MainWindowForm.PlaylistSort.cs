using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Polycode.NostalgicPlayer.Client.GuiPlayer.Services;
using Polycode.NostalgicPlayer.Controls.Menus;
using Polycode.NostalgicPlayer.Library.Containers;
using Polycode.NostalgicPlayer.Library.Loaders;
using Polycode.NostalgicPlayer.Logic.Containers;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private enum PlaylistSortField { Artist, Album, Platform, Format }
		private bool sortingPlaylist;

		private void AddPlaylistSortOptions(ToolStripItemCollection menu)
		{
			var alphabetic = new NostalgicToolStripMenuItem("Alphabetical (A–Z)");
			alphabetic.Click += SortMenu_AZ;
			var reverse = new NostalgicToolStripMenuItem("Alphabetical (Z–A)");
			reverse.Click += SortMenu_ZA;
			menu.Add(alphabetic);
			menu.Add(reverse);

			foreach ((PlaylistSortField field, string caption) in new[]
			{
				(PlaylistSortField.Artist, "Artist"),
				(PlaylistSortField.Album, "Album"),
				(PlaylistSortField.Platform, "Platform"),
				(PlaylistSortField.Format, "Format")
			})
			{
				var item = new NostalgicToolStripMenuItem(caption);
				item.Click += async (_, _) => await SortPlaylistByMetadata(field);
				menu.Add(item);
			}

			var shuffle = new NostalgicToolStripMenuItem("Shuffle");
			shuffle.Click += SortMenu_Shuffle;
			menu.Add(shuffle);
		}

		private async Task SortPlaylistByMetadata(PlaylistSortField field)
		{
			if (sortingPlaylist || moduleList.Items.Count < 2)
				return;

			var tab = activePlaylistTab;
			var items = moduleList.Items.ToArray();
			sortingPlaylist = true;
			try
			{
				var comparer = StringComparer.CurrentCultureIgnoreCase;
				var ordered = await Task.Run(() =>
				{
					// Playlists can contain the same file more than once.
					var keys = new Dictionary<string, string>(StringComparer.Ordinal);
					return items.Select(item =>
					{
						string source = item.ListItem.Source;
						if (!keys.TryGetValue(source, out string key))
						{
							key = GetPlaylistSortKey(item, field);
							keys.Add(source, key);
						}

						return (Item: item, Key: key);
					}).OrderBy(entry => string.IsNullOrWhiteSpace(entry.Key))
						.ThenBy(entry => entry.Key, comparer)
						.ThenBy(entry => entry.Item.ListItem.DisplayName, comparer)
						.Select(entry => entry.Item).ToArray();
				});

				// Do not apply a stale sort to another tab or to an edited playlist.
				if (!IsDisposed && !Disposing && tab == activePlaylistTab && moduleList.Items.SequenceEqual(items))
					ApplyPlaylistOrder(ordered);
			}
			finally
			{
				sortingPlaylist = false;
			}
		}

		private void ApplyPlaylistOrder(ModuleListListItem[] ordered)
		{
			var selected = moduleList.SelectedItems.ToHashSet();
			moduleList.BeginUpdate();
			try
			{
				moduleList.Items.Clear();
				moduleList.Items.AddRange(ordered);
				moduleList.SetSelectedIndexes(Enumerable.Range(0, ordered.Length).Where(index => selected.Contains(ordered[index])));
			}
			finally
			{
				moduleList.EndUpdate();
			}

			moduleHandler.FreeExtraModules();
		}

		private string GetPlaylistSortKey(ModuleListListItem item, PlaylistSortField field)
		{
			ModuleInfoStatic info = null;
			string format = null;
			if (item.ListItem.CreateLoader(waveExportLoaderFactory) is Loader loader)
			{
				try
				{
					if (field == PlaylistSortField.Format)
					{
						if (loader.FindPlayer(item.ListItem.Source, out _))
							format = loader.PlayerAgentInfo.TypeName;
					}
					else if (loader.Load(item.ListItem.Source, out _))
						info = loader.GetLoadedModuleInformation();
				}
				catch (Exception ex)
				{
					Debug.WriteLine($"Unable to read playlist sort metadata: {ex.Message}");
				}
				finally
				{
					loader.Unload();
				}
			}

			string extension = Path.GetExtension(item.ListItem.DisplayName);
			switch (field)
			{
				case PlaylistSortField.Artist:
				{
					string artist = info == null ? null : WaveExportOutput.GetExportCredits(info, true, false).Artist;
					if (!string.IsNullOrWhiteSpace(artist))
						return artist;

					string filename = Path.GetFileNameWithoutExtension(item.ListItem.DisplayName);
					int separator = filename.IndexOf(" - ", StringComparison.Ordinal);
					return separator > 0 ? filename[..separator].Trim() : null;
				}

				case PlaylistSortField.Album:
					return info == null ? null : WaveExportOutput.GetExportCredits(info, true, true).Album;

				case PlaylistSortField.Platform:
				{
					string platform = WaveExportOutput.FindCredit(info?.Comment ?? [], @"(?:platform|computer|system)\s*[:=]");
					if (platform.Length != 0)
						return platform;

					if (info?.PlayerAgentInfo?.AgentId == WaveExportOutput.SidPlayerAgentId)
						return "Commodore 64";

					return extension.ToLowerInvariant() switch
					{
						".s3m" or ".it" or ".xm" => "DOS / PC",
						".ahx" or ".thx" or ".med" or ".mmd0" or ".mmd1" or ".mmd2" or ".mmd3" or ".rk" => "Amiga",
						".ay" or ".emul" => "ZX Spectrum / Amstrad CPC",
						_ => null
					};
				}

				default:
					return string.IsNullOrWhiteSpace(format) ? extension.TrimStart('.').ToUpperInvariant() : format;
			}
		}
	}
}
