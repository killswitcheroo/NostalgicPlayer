using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Polycode.NostalgicPlayer.Client.GuiPlayer.Services;
using Polycode.NostalgicPlayer.Kit.Containers;
using Polycode.NostalgicPlayer.Kit.Interfaces;
using Polycode.NostalgicPlayer.Library.Containers;
using Polycode.NostalgicPlayer.Library.Loaders;
using Polycode.NostalgicPlayer.Logic.Containers;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private static readonly Guid PcmWaveFormat = new("8e1352d0-863e-4e7f-8f43-dadc01f6558f");
		private ILoaderFactory waveExportLoaderFactory;
		private CancellationTokenSource waveExportCancellation;

		private async void ExportWaveButton_Click(object sender, EventArgs e)
		{
			if (waveExportCancellation != null)
			{
				waveExportCancellation.Cancel();
				exportWaveButton.Enabled = false;
				return;
			}

			ModuleListListItem[] items = moduleList.SelectedItems.Any()
				? moduleList.SelectedItems.ToArray()
				: moduleList.Items.ToArray();
			if (items.Length == 0)
			{
				ShowSimpleErrorMessage("Add modules to the playlist before exporting.");
				return;
			}

			AgentInfo wave = agentManager.GetAgent(AgentType.SampleConverters, PcmWaveFormat);
			if (wave == null || !wave.Enabled)
			{
				ShowSimpleErrorMessage("Enable the RIFF WAVE (PCM) converter in Settings → Agents.");
				return;
			}

			using var dialog = new FolderBrowserDialog
			{
				Description = $"Choose where to save {items.Length} WAV file(s).",
				UseDescriptionForTitle = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
				return;

			var inputs = items.Select(item => (item.ListItem, SubSong: item.DefaultSubSong ?? -1)).ToArray();
			string directory = dialog.SelectedPath;
			using var cancellation = new CancellationTokenSource();
			waveExportCancellation = cancellation;
			exportWaveButton.Text = "Stop";
			exportWaveButton.AccessibleName = "Cancel WAV export";

			try
			{
				var errors = new List<string>();
				int completed = await Task.Run(() =>
				{
					int count = 0;
					foreach (var (item, subSong) in inputs)
					{
						if (cancellation.IsCancellationRequested)
							break;

						try
						{
							if (item.CreateLoader(waveExportLoaderFactory) is not Loader loader)
								throw new InvalidOperationException("WAV export requires a local tracker module.");

							var saver = (ISampleSaverAgent)wave.Agent.CreateInstance(wave.TypeId);
							string name = Path.GetFileNameWithoutExtension(item.DisplayName);
							foreach (char invalid in Path.GetInvalidFileNameChars())
								name = name.Replace(invalid, '_');

							WaveExportOutput.Export(loader, item.Source, subSong, saver, directory,
								string.IsNullOrWhiteSpace(name) ? "Module" : name, cancellation.Token);
							count++;
						}
						catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
						{
							break;
						}
						catch (Exception ex)
						{
							errors.Add($"{item.DisplayName}: {ex.Message}");
						}
					}

					return count;
				});

				string message = $"Saved {completed} of {inputs.Length} WAV file(s) to {directory}.";
				if (cancellation.IsCancellationRequested)
					message += "\r\nExport cancelled.";
				if (errors.Count > 0)
					message += "\r\n\r\n" + string.Join("\r\n", errors.Take(8)) +
						(errors.Count > 8 ? $"\r\n{errors.Count - 8} more file(s) failed." : "");

				MessageBox.Show(this, message, "Export WAV", MessageBoxButtons.OK,
					errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
			}
			finally
			{
				waveExportCancellation = null;
				exportWaveButton.Text = "WAV";
				exportWaveButton.AccessibleName = "Export WAV";
				exportWaveButton.Enabled = true;
			}
		}

		private void CancelWaveExportOnClose(object sender, FormClosingEventArgs e)
		{
			if (waveExportCancellation == null || e.CloseReason != CloseReason.UserClosing)
				return;

			e.Cancel = true;
			waveExportCancellation.Cancel();
			exportWaveButton.Enabled = false;
		}
	}
}
