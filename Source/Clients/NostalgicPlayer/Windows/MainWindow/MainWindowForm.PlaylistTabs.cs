using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Polycode.NostalgicPlayer.Controls.Buttons;
using Polycode.NostalgicPlayer.Controls.Containers;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;
using Polycode.NostalgicPlayer.Logic.Containers;
using Polycode.NostalgicPlayer.Logic.Playlists;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private sealed record PlaylistTabSnapshot(string Name, PlaylistFileInfo[] Items);
		private sealed record PlaylistWorkspace(int SelectedIndex, PlaylistTabSnapshot[] Tabs);

		private NostalgicTab playlistTabs;
		private NostalgicTabPage activePlaylistTab;
		private SplitContainer playlistSplit;
		private TreeView playlistTree;
		private bool treeUpdatePending;
		private int nextPlaylistNumber = 2;
		private bool restoringPlaylistTabs;

		private string PlaylistWorkspacePath => Path.Combine(platformPath.SettingsPath, "PlaylistTabs.json");

		private void InitializePlaylistTabs(ITheme theme)
		{
			var container = new TableLayoutPanel
			{
				Name = "playlistWorkspace",
				Bounds = moduleList.Bounds,
				Anchor = moduleList.Anchor,
				ColumnCount = 1,
				RowCount = 2,
				Margin = Padding.Empty
			};
			container.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
			container.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			container.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

			var commands = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
			var add = new NostalgicButton { Text = "+ Tab", AutoSize = true, AccessibleName = "New playlist tab", Margin = new Padding(0, 0, 4, 0) };
			var open = new NostalgicButton { Text = "Open", AutoSize = true, AccessibleName = "Open playlist in new tab", Margin = new Padding(0, 0, 4, 0) };
			var save = new NostalgicButton { Text = "Save", AutoSize = true, AccessibleName = "Save current playlist", Margin = new Padding(0, 0, 4, 0) };
			add.Click += (_, _) => AddPlaylistTab($"Playlist {nextPlaylistNumber++}", []);
			open.Click += (_, _) => OpenPlaylistTab();
			save.Click += DiskMenu_SaveList;
			add.SetTheme(theme);
			open.SetTheme(theme);
			save.SetTheme(theme);
			commands.Controls.AddRange([add, open, save]);
			container.Controls.Add(commands, 0, 0);

			playlistTabs = new NostalgicTab { Dock = DockStyle.Fill, Margin = Padding.Empty, AccessibleName = "Playlists" };
			playlistTabs.SetTheme(theme);
			playlistTabs.BeginInit();
			playlistTabs.Pages.Add(new NostalgicTabPage { Text = "Playlist", Tag = Array.Empty<ModuleListListItem>() });
			playlistTabs.EndInit();
			container.Controls.Add(playlistTabs, 0, 1);

			var menu = new ContextMenuStrip();
			menu.Items.Add("Rename tab…", null, (_, _) => RenamePlaylistTab());
			menu.Items.Add("Close tab", null, (_, _) => ClosePlaylistTab());
			menu.Opening += (_, _) => menu.Items[1].Enabled = playlistTabs.Pages.Count > 1;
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
				BackColor = Color.FromArgb(21, 25, 28),
				ForeColor = Color.Gainsboro,
				HideSelection = false,
				ShowNodeToolTips = true,
				AccessibleName = "Playlist folder tree"
			};
			playlistTree.AfterSelect += (_, e) => SelectPlaylistTreeItems(e.Node);
			playlistTree.NodeMouseDoubleClick += (_, e) =>
			{
				if (e.Node.Tag is ModuleListListItem item)
				{
					StopAndFreeModule();
					LoadAndPlayModule(item);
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
			MinimumSize = new Size(Math.Max(MinimumSize.Width, 500), MinimumSize.Height + 50);
		}

		private void AddPlaylistTab(string name, ModuleListListItem[] items)
		{
			var page = new NostalgicTabPage { Text = name, Tag = items };
			playlistTabs.Pages.Add(page);
			playlistTabs.SelectedTab = page;
		}

		private void SwitchPlaylistTab()
		{
			if (restoringPlaylistTabs || playlistTabs.SelectedTab is not NostalgicTabPage page || page == activePlaylistTab)
				return;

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
			if (activePlaylistTab == null || playlistTabs.Pages.Count < 2)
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

				foreach (ModuleListListItem item in moduleList.Items)
				{
					TreeNodeCollection nodes = playlistTree.Nodes;
					string[] folders = item.FolderPath ?? [];
					for (int depth = 0; depth < folders.Length; depth++)
					{
						string folder = folders[depth];
						if (string.IsNullOrWhiteSpace(folder))
							continue;

						TreeNode existing = nodes[folder];
						if (existing == null)
						{
							string name = depth == 0 ? Path.GetFileName(folder) : folder;
							existing = nodes.Add(folder, string.IsNullOrEmpty(name) ? folder : name);
							existing.ToolTipText = folder;
						}

						nodes = existing.Nodes;
					}

					nodes.Add(new TreeNode(item.ListItem.DisplayName) { Tag = item });
				}

				foreach (TreeNode root in playlistTree.Nodes)
				{
					if (root.Tag == null)
						root.Expand();
				}
			}
			finally
			{
				playlistTree.EndUpdate();
			}
		}

		private void SelectPlaylistTreeItems(TreeNode node)
		{
			var items = new HashSet<ModuleListListItem>();
			var pending = new Stack<TreeNode>();
			if (node == null)
				return;

			pending.Push(node);
			while (pending.TryPop(out TreeNode current))
			{
				if (current.Tag is ModuleListListItem item)
					items.Add(item);
				foreach (TreeNode child in current.Nodes)
					pending.Push(child);
			}

			int[] indexes = moduleList.Items.Select((item, index) => (item, index))
				.Where(entry => items.Contains(entry.item)).Select(entry => entry.index).ToArray();
			moduleList.SetSelectedIndexes(indexes);
			if (indexes.Length > 0)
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

				restoringPlaylistTabs = true;
				try
				{
					activePlaylistTab.Controls.Remove(playlistSplit);
					playlistTabs.Pages.Remove(activePlaylistTab);
					activePlaylistTab.Dispose();
					activePlaylistTab = null;
					foreach (NostalgicTabPage page in pages)
						playlistTabs.Pages.Add(page);
					playlistTabs.SelectedIndex = Math.Clamp(workspace.SelectedIndex, 0, pages.Length - 1);
					nextPlaylistNumber = pages.Length + 1;
				}
				finally
				{
					restoringPlaylistTabs = false;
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

				var tabs = playlistTabs.Pages.Select(page => new PlaylistTabSnapshot(page.Text,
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
