using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Polycode.NostalgicPlayer.Kit.Bases;
using Polycode.NostalgicPlayer.Kit.Containers;
using Polycode.NostalgicPlayer.Kit.Containers.Flags;
using Polycode.NostalgicPlayer.Kit.Interfaces;
using Polycode.NostalgicPlayer.Kit.Streams;
using Polycode.NostalgicPlayer.Library.Containers;
using Polycode.NostalgicPlayer.Library.Loaders;
using Polycode.NostalgicPlayer.Library.Players;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Services
{
	internal sealed class WaveExportOutput : OutputAgentBase
	{
		private const int Frequency = 44100;
		private const int Channels = 2;
		private const int FramesPerBuffer = 4096;
		private const int MaximumFrames = Frequency * 60 * 30;

		private SoundStream stream;

		internal static void Export(LoaderBase loader, string source, int subSong, ISampleSaverAgent saver, string directory, string name, CancellationToken cancellationToken)
		{
			if (!loader.Load(source, out string error))
				throw new InvalidOperationException(error);

			try
			{
				if (loader.Player is not IModulePlayer player)
					throw new InvalidOperationException("WAV export requires a tracker module.");

				var output = new WaveExportOutput();
				var config = new PlayerConfiguration(output, loader, SurroundMode.None, false,
					new MixerConfiguration { EnableAmigaFilter = true, StereoSeparator = 100 }) { EnableVisuals = false };
				if (!player.InitPlayer(config, out error))
					throw new InvalidOperationException(error);

				try
				{
					cancellationToken.ThrowIfCancellationRequested();
					if (!player.SelectSong(subSong, out error) || !player.StartPlaying(loader, out error))
						throw new InvalidOperationException(error);

					try
					{
						output.WriteWave(saver, directory, name, player.StaticModuleInformation.Title,
							player.StaticModuleInformation.Author, cancellationToken);
					}
					finally
					{
						player.StopPlaying();
					}
				}
				finally
				{
					player.CleanupPlayer();
				}
			}
			finally
			{
				loader.Unload();
			}
		}

		private void WriteWave(ISampleSaverAgent saver, string directory, string name, string title, string author, CancellationToken cancellationToken)
		{
			string temporaryFile = Path.Combine(directory, $".{Guid.NewGuid():N}.wav.tmp");
			try
			{
				var format = new SaveSampleFormatInfo(16, Channels, Frequency, 0, 0, title, author);
				try
				{
					if (!saver.InitSaver(format, out string error))
						throw new InvalidOperationException(error);

					using var file = new FileStream(temporaryFile, FileMode.CreateNew);
					saver.SaveHeader(file);
					byte[] buffer = new byte[FramesPerBuffer * Channels * OutputInfo.BytesPerSample];
					int[] samples = new int[FramesPerBuffer * Channels];
					int totalFrames = 0;
					do
					{
						cancellationToken.ThrowIfCancellationRequested();
						int frames = stream.Read(buffer, 0, FramesPerBuffer);
						if (frames == 0)
						{
							if (stream.HasEndReached && totalFrames > 0)
								break;

							throw new InvalidOperationException("The module stopped producing audio.");
						}

						int sampleCount = frames * Channels;
						MemoryMarshal.Cast<byte, int>(buffer.AsSpan(0, sampleCount * sizeof(int))).CopyTo(samples);
						saver.SaveData(file, samples, sampleCount);
						totalFrames += frames;

						if (totalFrames >= MaximumFrames && !stream.HasEndReached)
							throw new InvalidOperationException("The module did not end within 30 minutes of audio.");
					} while (!stream.HasEndReached);

					saver.SaveTail(file);
				}
				finally
				{
					saver.CleanupSaver();
				}

				cancellationToken.ThrowIfCancellationRequested();
				for (int suffix = 1; ; suffix++)
				{
					string fileName = suffix == 1 ? $"{name}.wav" : $"{name} ({suffix}).wav";
					string destination = Path.Combine(directory, fileName);
					try
					{
						File.Move(temporaryFile, destination);
						break;
					}
					catch (IOException) when (File.Exists(destination))
					{
						// Another export already uses this name.
					}
				}
			}
			finally
			{
				File.Delete(temporaryFile);
			}
		}

		public override AgentResult SwitchStream(SoundStream soundStream, string fileName, string moduleName, string author, out string errorMessage)
		{
			soundStream.SetOutputFormat(new OutputInfo(Channels, Frequency, FramesPerBuffer, SpeakerFlag.FrontLeft | SpeakerFlag.FrontRight));
			stream = soundStream;
			errorMessage = string.Empty;
			return AgentResult.Ok;
		}

		public override void Play() { }
		public override void Stop() { }
		public override void Pause() { }
		public override void SetMasterVolume(int volume) { }
	}
}
