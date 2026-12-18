using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Polycode.NostalgicPlayer.Controls.Containers;
using Polycode.NostalgicPlayer.Controls.Menus;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;
using Polycode.NostalgicPlayer.Logic.Containers;
using Polycode.NostalgicPlayer.Logic.Playlists;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private sealed record PlaylistTabSnapshot(string Name, PlaylistFileInfo[] Items);
		private sealed record PlaylistWorkspace(int SelectedIndex, PlaylistTabSnapshot[] Tabs);

		private sealed record PlaylistTreeTrack(int Index, ModuleListListItem Item);

		private sealed class PlaylistTreeFolder(string name, string tooltip = null)
		{
			private readonly Dictionary<string, PlaylistTreeFolder> folders = new(StringComparer.OrdinalIgnoreCase);
			public string Name { get; } = name;
			public string Tooltip { get; } = tooltip;
			public List<object> Entries { get; } = [];

			public PlaylistTreeFolder GetFolder(string key, string displayName)
			{
				if (!folders.TryGetValue(key, out PlaylistTreeFolder folder))
				{
					folder = new PlaylistTreeFolder(displayName, key);
					folders.Add(key, folder);
					Entries.Add(folder);
				}

				return folder;
			}
		}

		private NostalgicTab playlistTabs;
		private NostalgicTabPage activePlaylistTab;
		private NostalgicTabPage addPlaylistTab;
		private SplitContainer playlistSplit;
		private TreeView playlistTree;
		private bool treeUpdatePending;
		private int nextPlaylistNumber = 2;
		private bool updatingPlaylistTabs;

		private string PlaylistWorkspacePath => Path.Combine(platformPath.SettingsPath, "PlaylistTabs.json");

		private void InitializePlaylistTabs(ITheme theme)
		{
			var playlistsMenu = new NostalgicToolStripMenuItem("&Playlists");
			var open = new NostalgicToolStripMenuItem("&Open…");
			var save = new NostalgicToolStripMenuItem("&Save…");
			open.Click += (_, _) => OpenPlaylistTab();
			save.Click += DiskMenu_SaveList;
			var sort = new NostalgicToolStripMenuItem("&Sort");
			AddPlaylistSortOptions(sort.DropDownItems);
			playlistsMenu.DropDownItems.AddRange([open, save, sort]);
			menuBar.Items.Insert(1, playlistsMenu);

			var container = new Panel
			{
				Name = "playlistWorkspace",
				Bounds = moduleList.Bounds,
				Anchor = moduleList.Anchor
			};

			playlistTabs = new NostalgicTab { Dock = DockStyle.Fill, Margin = Padding.Empty, AccessibleName = "Playlists" };
			playlistTabs.SetTheme(theme);
			playlistTabs.BeginInit();
			playlistTabs.Pages.Add(new NostalgicTabPage { Text = "Playlist", Tag = Array.Empty<ModuleListListItem>() });
			addPlaylistTab = new NostalgicTabPage { Text = "+", AccessibleName = "New playlist tab", ToolTipText = "New playlist tab" };
			playlistTabs.ShowToolTips = true;
			playlistTabs.Pages.Add(addPlaylistTab);
			playlistTabs.EndInit();
			container.Controls.Add(playlistTabs);

			var menu = new ContextMenuStrip();
			menu.Items.Add("Rename tab…", null, (_, _) => RenamePlaylistTab());
			menu.Items.Add("Close tab", null, (_, _) => ClosePlaylistTab());
			menu.Opening += (_, _) => menu.Items[1].Enabled = playlistTabs.Pages.Count > 2;
			playlistTabs.ContextMenuStrip = menu;

			playlistSplit = new SplitContainer
			{
				Dock = DockStyle.Fill,
				Size = new Size(360, 100),
				SplitterDistance = 150,
				Panel1MinSize = 90,
				Panel2MinSize = 100,
				Panel1Collapsed = true
			};
			playlistTree = new TreeView
			{
				Dock = DockStyle.Fill,
				AllowDrop = true,
				BackColor = theme.ModuleListColors.BackgroundColor,
				ForeColor = theme.ModuleListColors.NormalItemTextColor,
				HideSelection = false,
				ShowNodeToolTips = true,
				AccessibleName = "Playlist folder tree"
			};
			playlistTree.BeforeExpand += (_, e) =>
			{
				if (e.Node.Tag is PlaylistTreeFolder folder && e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Tag == null)
					PopulatePlaylistTreeNodes(e.Node.Nodes, folder);
			};
			playlistTree.AfterSelect += (_, e) => SelectPlaylistTreeItems(e.Node);
			playlistTree.NodeMouseDoubleClick += (_, e) =>
			{
				if (!treeUpdatePending && e.Node.Tag is PlaylistTreeTrack track)
				{
					StopAndFreeModule();
					LoadAndPlayModule(track.Item);
				}
			};
			playlistTree.DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
				? e.AllowedEffect & DragDropEffects.Copy : DragDropEffects.None;
			playlistTree.DragDrop += (_, e) =>
			{
				if (e.Data?.GetData(DataFormats.FileDrop) is string[] files)
					AddFilesToList(files, checkForList: true);
			};
			playlistSplit.Panel1.Controls.Add(playlistTree);
			moduleList.Dock = DockStyle.Fill;
			playlistSplit.Panel2.Controls.Add(moduleList);
			activePlaylistTab = playlistTabs.Pages[0];
			activePlaylistTab.Controls.Add(playlistSplit);
			playlistTabs.SelectedIndexChanged += (_, _) => SwitchPlaylistTab();
			Controls.Add(container);
			moduleList.Items.Changed += (_, _) => QueuePlaylistTreeUpdate();
			MinimumSize = new Size(Math.Max(MinimumSize.Width, 500), MinimumSize.Height + 24);
		}

		private void AddPlaylistTab(string name, ModuleListListItem[] items)
		{
			var page = new NostalgicTabPage { Text = name, Tag = items };
			updatingPlaylistTabs = true;
			try
			{
				playlistTabs.Pages.Insert(playlistTabs.Pages.Count - 1, page);
				playlistTabs.SelectedTab = page;
			}
			finally
			{
				updatingPlaylistTabs = false;
			}

			SwitchPlaylistTab();
		}

		private void SwitchPlaylistTab()
		{
			if (updatingPlaylistTabs || playlistTabs.SelectedTab is not NostalgicTabPage page || page == activePlaylistTab)
				return;

			if (page == addPlaylistTab)
			{
				AddPlaylistTab($"Playlist {nextPlaylistNumber++}", []);
				return;
			}

			searchPopupControl.Visible = false;
			moduleHandler.FreeExtraModules();
			StopAndFreeModule();
			if (activePlaylistTab != null)
				activePlaylistTab.Tag = moduleList.Items.ToArray();

			ModuleListListItem[] items = (ModuleListListItem[])page.Tag;
			activePlaylistTab = page;
			page.Controls.Add(playlistSplit);

			moduleList.BeginUpdate();
			try
			{
				EmptyList();
				moduleList.Items.AddRange(items);
				listTime = TimeSpan.FromTicks(items.Sum(item => item.Duration.Ticks));
			}
			finally
			{
				moduleList.EndUpdate();
			}

			UpdateControls();
			fileScanner.ScanItems(items.Where(item => !item.HaveTime));
		}

		private void OpenPlaylistTab()
		{
			if (ShowLoadListFileDialog() != DialogResult.OK)
				return;

			string fileName = loadListFileDialog.FileName;
			try
			{
				string extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
				using FileStream stream = File.OpenRead(fileName);
				IPlaylist playlist = playlistFactory.GetPlaylist(stream, extension);
				if (playlist == null)
					throw new InvalidDataException(string.Format(Resources.IDS_ERR_UNKNOWN_LIST_FORMAT, fileName));

				ModuleListListItem[] items = playlist.LoadList(Path.GetDirectoryName(fileName), stream, extension)
					.Select(listItemMapper.Convert).ToArray();
				AddPlaylistTab(Path.GetFileNameWithoutExtension(fileName), items);
			}
			catch (Exception ex)
			{
				ShowSimpleErrorMessage(string.Format(Resources.IDS_ERR_LOAD_LIST, ex.Message));
			}
		}

		private void RenamePlaylistTab()
		{
			if (activePlaylistTab == null)
				return;

			string name = Microsoft.VisualBasic.Interaction.InputBox("Enter a name for this playlist tab.", "Rename tab", activePlaylistTab.Text).Trim();
			if (name.Length > 0)
				activePlaylistTab.Text = name;
		}

		private void ClosePlaylistTab()
		{
			if (activePlaylistTab == null || playlistTabs.Pages.Count < 3)
				return;

			if (moduleList.Items.Count > 0 && MessageBox.Show(this, "Close this tab? Save the playlist first if you want to keep its current contents.",
				"Close playlist tab", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
				return;

			NostalgicTabPage closing = activePlaylistTab;
			int index = playlistTabs.SelectedIndex;
			playlistTabs.SelectedTab = playlistTabs.Pages[index == 0 ? 1 : index - 1];
			playlistTabs.Pages.Remove(closing);
			closing.Dispose();
		}

		private void QueuePlaylistTreeUpdate()
		{
			if (treeUpdatePending || !IsHandleCreated || IsDisposed)
				return;

			treeUpdatePending = true;
			BeginInvoke(() =>
			{
				treeUpdatePending = false;
				if (!IsDisposed && !Disposing)
					UpdatePlaylistTree();
			});
		}

		private void UpdatePlaylistTree()
		{
			bool grouped = moduleList.Items.Any(item => item.FolderPath?.Length > 0);
			playlistSplit.Panel1Collapsed = !grouped;

			playlistTree.BeginUpdate();
			try
			{
				playlistTree.Nodes.Clear();
				if (!grouped)
					return;

				var root = new PlaylistTreeFolder(string.Empty);
				for (int index = 0; index < moduleList.Items.Count; index++)
				{
					ModuleListListItem item = moduleList.Items[index];
					PlaylistTreeFolder parent = root;
					string[] folders = item.FolderPath ?? [];
					for (int depth = 0; depth < folders.Length; depth++)
					{
						string folder = folders[depth];
						if (string.IsNullOrWhiteSpace(folder))
							continue;

						string name = depth == 0 ? Path.GetFileName(folder) : folder;
						parent = parent.GetFolder(folder, string.IsNullOrEmpty(name) ? folder : name);
					}

					parent.Entries.Add(new PlaylistTreeTrack(index, item));
				}

				PopulatePlaylistTreeNodes(playlistTree.Nodes, root);
				foreach (TreeNode node in playlistTree.Nodes)
				{
					if (node.Tag is PlaylistTreeFolder)
						node.Expand();
				}
			}
			finally
			{
				playlistTree.EndUpdate();
			}
		}

		private static void PopulatePlaylistTreeNodes(TreeNodeCollection nodes, PlaylistTreeFolder folder)
		{
			nodes.Clear();
			foreach (object entry in folder.Entries)
			{
				if (entry is PlaylistTreeFolder child)
				{
					var node = new TreeNode(child.Name) { Tag = child, ToolTipText = child.Tooltip };
					if (child.Entries.Count > 0)
						node.Nodes.Add(new TreeNode());
					nodes.Add(node);
				}
				else if (entry is PlaylistTreeTrack track)
					nodes.Add(new TreeNode(track.Item.ListItem.DisplayName) { Tag = track });
			}
		}

		private void SelectPlaylistTreeItems(TreeNode node)
		{
			if (treeUpdatePending || node?.Tag == null)
				return;

			var indexes = new List<int>();
			var pending = new Stack<object>();
			pending.Push(node.Tag);
			while (pending.TryPop(out object entry))
			{
				if (entry is PlaylistTreeTrack track)
					indexes.Add(track.Index);
				else if (entry is PlaylistTreeFolder folder)
				{
					foreach (object child in folder.Entries)
						pending.Push(child);
				}
			}

			indexes.Sort();
			moduleList.SetSelectedIndexes(indexes);
			if (indexes.Count > 0)
				moduleList.TopIndex = indexes[0];
		}

		private void RestoreRememberedPlaybackPosition()
		{
			var settings = applicationContext.Container.GetInstance<Containers.Settings.RememberListSettings>();
			if (settings.ListPosition != -1)
				LoadAndPlayModule(settings.ListPosition, settings.SubSong, settings.ModulePosition);
		}

		private bool RestorePlaylistTabs()
		{
			if (!optionSettings.RememberList || !File.Exists(PlaylistWorkspacePath))
				return false;

			try
			{
				var workspace = JsonSerializer.Deserialize<PlaylistWorkspace>(File.ReadAllText(PlaylistWorkspacePath));
				if (workspace?.Tabs == null || workspace.Tabs.Length == 0)
					return false;

				var pages = workspace.Tabs.Select(tab => new NostalgicTabPage
				{
					Text = tab.Name,
					Tag = tab.Items.Select(listItemMapper.Convert).ToArray()
				}).ToArray();

				updatingPlaylistTabs = true;
				try
				{
					activePlaylistTab.Controls.Remove(playlistSplit);
					playlistTabs.Pages.Remove(activePlaylistTab);
					activePlaylistTab.Dispose();
					activePlaylistTab = null;
					foreach (NostalgicTabPage page in pages)
						playlistTabs.Pages.Insert(playlistTabs.Pages.Count - 1, page);
					playlistTabs.SelectedIndex = Math.Clamp(workspace.SelectedIndex, 0, pages.Length - 1);
					nextPlaylistNumber = pages.Length + 1;
				}
				finally
				{
					updatingPlaylistTabs = false;
				}

				SwitchPlaylistTab();
				return true;
			}
			catch (Exception ex)
			{
				ShowSimpleErrorMessage($"Could not restore the playlist tabs. {ex.Message}");
				return false;
			}
		}

		private void SavePlaylistTabs()
		{
			string temporaryPath = PlaylistWorkspacePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				if (!optionSettings.RememberList)
				{
					File.Delete(PlaylistWorkspacePath);
					return;
				}

				var tabs = playlistTabs.Pages.Where(page => page != addPlaylistTab).Select(page => new PlaylistTabSnapshot(page.Text,
					(page == activePlaylistTab ? moduleList.Items.ToArray() : (ModuleListListItem[])page.Tag)
					.Select(listItemMapper.Convert).ToArray())).ToArray();
				if (tabs.Length == 1 && tabs[0].Name == "Playlist")
				{
					File.Delete(PlaylistWorkspacePath);
					return;
				}

				Directory.CreateDirectory(platformPath.SettingsPath);
				File.WriteAllText(temporaryPath, JsonSerializer.Serialize(new PlaylistWorkspace(playlistTabs.SelectedIndex, tabs)));
				File.Move(temporaryPath, PlaylistWorkspacePath, overwrite: true);
			}
			catch (Exception ex)
			{
				ShowSimpleErrorMessage($"Could not save the playlist tabs. {ex.Message}");
			}
			finally
			{
				if (File.Exists(temporaryPath))
				{
					try { File.Delete(temporaryPath); }
					catch (IOException) { }
					catch (UnauthorizedAccessException) { }
				}
			}
		}
	}
}
