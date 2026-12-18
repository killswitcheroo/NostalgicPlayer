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

		private bool SelectExportFormat(out int? bitrate, out bool jointStereo, out bool metadataFileName, out int loopSeconds, out int fadeSeconds)
		{
			using var dialog = new Form
			{
				Text = "Export audio",
				StartPosition = FormStartPosition.CenterParent,
				FormBorderStyle = FormBorderStyle.FixedDialog,
				MaximizeBox = false,
				MinimizeBox = false,
				AutoSize = true,
				AutoSizeMode = AutoSizeMode.GrowAndShrink
			};
			var layout = new TableLayoutPanel { AutoSize = true, Padding = new Padding(12), ColumnCount = 2 };
			dialog.Controls.Add(layout);
			var format = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
			var rates = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
			var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
			var loopLength = new NumericUpDown { Minimum = 1, Maximum = 1800, Value = Math.Clamp(optionSettings.Mp3LoopSeconds, 1, 1800), AccessibleName = "Loop length (seconds)" };
			var fadeTime = new NumericUpDown { Minimum = 0, Maximum = 60, Value = Math.Clamp(optionSettings.Mp3FadeSeconds, 0, 60), AccessibleName = "Fade time (seconds)" };
			format.Items.AddRange(new object[] { "WAV", "MP3" });
			rates.Items.AddRange(new object[] { 64, 80, 96, 112, 128, 160, 192, 224, 256, 320 });
			mode.Items.AddRange(new object[] { "Stereo", "Joint Stereo" });
			format.SelectedIndexChanged += (_, _) => rates.Enabled = mode.Enabled = loopLength.Enabled = fadeTime.Enabled = format.SelectedIndex == 1;
			format.SelectedIndex = 0;
			rates.SelectedItem = 320;
			mode.SelectedIndex = 1;
			layout.Controls.Add(new Label { Text = "Format", AutoSize = true }, 0, 0);
			layout.Controls.Add(format, 1, 0);
			layout.Controls.Add(new Label { Text = "MP3 bitrate (kbps)", AutoSize = true }, 0, 1);
			layout.Controls.Add(rates, 1, 1);
			layout.Controls.Add(new Label { Text = "MP3 stereo mode", AutoSize = true }, 0, 2);
			layout.Controls.Add(mode, 1, 2);
			var useMetadata = new CheckBox { Text = "Use Artist - Song name for WAV filenames", AutoSize = true };
			layout.Controls.Add(new Label { Text = "Loop length (seconds)", AutoSize = true }, 0, 3);
			layout.Controls.Add(loopLength, 1, 3);
			layout.Controls.Add(new Label { Text = "Fade time (seconds)", AutoSize = true }, 0, 4);
			layout.Controls.Add(fadeTime, 1, 4);
			layout.Controls.Add(useMetadata, 0, 5);
			layout.SetColumnSpan(useMetadata, 2);
			var next = new Button { Text = "Next", DialogResult = DialogResult.OK };
			var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };
			layout.Controls.Add(cancel, 0, 6);
			layout.Controls.Add(next, 1, 6);
			dialog.AcceptButton = next;
			dialog.CancelButton = cancel;
			bool confirmed = dialog.ShowDialog(this) == DialogResult.OK;
			bitrate = format.SelectedIndex == 1 ? (int)rates.SelectedItem : null;
			jointStereo = mode.SelectedIndex == 1;
			metadataFileName = useMetadata.Checked;
			loopSeconds = (int)loopLength.Value;
			fadeSeconds = (int)fadeTime.Value;
			return confirmed;
		}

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

			if (!SelectExportFormat(out int? bitrate, out bool jointStereo, out bool metadataFileName, out int loopSeconds, out int fadeSeconds))
				return;

			string formatName = bitrate.HasValue ? "MP3" : "WAV";
			using var dialog = new FolderBrowserDialog
			{
				Description = $"Choose where to save {items.Length} {formatName} file(s).",
				UseDescriptionForTitle = true
			};
			if (dialog.ShowDialog(this) != DialogResult.OK)
				return;

			if (bitrate.HasValue)
			{
				optionSettings.Mp3LoopSeconds = loopSeconds;
				optionSettings.Mp3FadeSeconds = fadeSeconds;
			}

			var inputs = items.Select(item => (item.ListItem, SubSong: item.DefaultSubSong ?? -1)).ToArray();
			string directory = dialog.SelectedPath;
			using var cancellation = new CancellationTokenSource();
			waveExportCancellation = cancellation;
			exportWaveButton.Text = "Stop";
			exportWaveButton.AccessibleName = "Cancel audio export";

			try
			{
				var errors = new List<string>();
				int completed = await Task.Run(() =>
				{
					var archiveLookup = bitrate.HasValue ? DemozooMetadataLookup.FromSettings(platformPath.SettingsPath) : null;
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
							WaveExportOutput.Export(loader, item.Source, subSong, saver, directory,
								name, bitrate, jointStereo, metadataFileName, cancellation.Token, archiveLookup, loopSeconds, fadeSeconds);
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

				string message = $"Saved {completed} of {inputs.Length} {formatName} file(s) to {directory}.";
				if (cancellation.IsCancellationRequested)
					message += "\r\nExport cancelled.";
				if (errors.Count > 0)
					message += "\r\n\r\n" + string.Join("\r\n", errors.Take(8)) +
						(errors.Count > 8 ? $"\r\n{errors.Count - 8} more file(s) failed." : "");

				MessageBox.Show(this, message, "Export audio", MessageBoxButtons.OK,
					errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
			}
			finally
			{
				waveExportCancellation = null;
				exportWaveButton.Text = "Export";
				exportWaveButton.AccessibleName = "Export audio";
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
