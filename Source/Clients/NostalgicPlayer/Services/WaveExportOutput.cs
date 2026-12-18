using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Diagnostics;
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
		internal static readonly Guid SidPlayerAgentId = new("278F5859-79FF-49D5-A376-021EADA893E0");
		internal const int DefaultLoopSeconds = 180;
		internal const int DefaultFadeSeconds = 5;

		internal sealed record ExportCredits(string Artist, string Title, string Album, string Year);

		private SoundStream stream;

		internal static void Export(LoaderBase loader, string source, int subSong, ISampleSaverAgent saver, string directory, string name, int? bitrate, bool jointStereo, bool metadataFileName, CancellationToken cancellationToken, DemozooMetadataLookup archiveLookup = null, int loopSeconds = DefaultLoopSeconds, int fadeSeconds = DefaultFadeSeconds)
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
						ModuleInfoStatic info = player.StaticModuleInformation;
						ExportCredits credits = GetExportCredits(info, bitrate.HasValue || metadataFileName, bitrate.HasValue);
						if (bitrate.HasValue && archiveLookup != null)
							credits = EnrichCredits(credits, source, name, archiveLookup, cancellationToken);
						if (bitrate.HasValue || metadataFileName)
							name = FormatMetadataName(name, credits.Artist, credits.Title);
						name = SanitizeOutputName(name);
						DurationInfo durationInfo = player.PlayingModuleInformation.DurationInfo;
						TimeSpan duration = durationInfo?.TotalTime ?? TimeSpan.Zero;
						bool isSid = loader.PlayerAgentInfo.AgentId == SidPlayerAgentId;
						bool extendLoop = bitrate.HasValue && (isSid || durationInfo?.IsLooping == true);
						int fadeStartSeconds = loopSeconds;
						int? frameLimit = null;
						if (extendLoop)
						{
							// Keep at least one full pass before fading longer loops.
							fadeStartSeconds = Math.Max(loopSeconds, (int)Math.Min(duration.TotalSeconds, MaximumFrames / Frequency));
							frameLimit = (fadeStartSeconds + fadeSeconds) * Frequency;
						}
						else if (isSid)
						{
							double seconds = duration > TimeSpan.Zero ? duration.TotalSeconds : DefaultLoopSeconds;
							frameLimit = (int)Math.Clamp(Math.Ceiling(seconds * Frequency), 1, MaximumFrames);
						}

						output.WriteWave(saver, directory, name, credits, bitrate, jointStereo, frameLimit, extendLoop, fadeStartSeconds, fadeSeconds, cancellationToken);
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

		internal static ExportCredits GetExportCredits(ModuleInfoStatic info, bool includeInstrumentCredits, bool includeAlbum)
		{
			string artist = info.Author?.Trim();
			string title = info.Title?.Trim();
			string album = null;
			if (includeInstrumentCredits && (includeAlbum || string.IsNullOrEmpty(artist) || string.IsNullOrEmpty(title)))
			{
				string[] credits = (info.Instruments?.Select(instrument => instrument.Name) ?? Enumerable.Empty<string>())
					.Concat(info.Samples?.Select(sample => sample.Name) ?? Enumerable.Empty<string>())
					.Concat(info.Comment ?? []).ToArray();

				if (string.IsNullOrEmpty(artist))
					artist = FindCredit(credits, @"(?:artist|composer|author)\s*[:=]|(?:composed|written|music)\s+by\b\s*[:=]?");

				if (string.IsNullOrEmpty(title))
					title = FindCredit(credits, @"(?:song\s+(?:name|title)|title|track\s+title)\s*[:=]");

				if (includeAlbum)
					album = FindCredit(credits, @"(?:album|source\s+game|game|demo|intro|competition|compo)\s*[:=]");
			}

			return new ExportCredits(artist, title, album, null);
		}

		private static ExportCredits EnrichCredits(ExportCredits credits, string source, string originalName, DemozooMetadataLookup lookup, CancellationToken cancellationToken)
		{
			string title = string.IsNullOrEmpty(credits.Title) ? originalName : credits.Title;
			string artistHint = credits.Artist;
			if (string.IsNullOrEmpty(artistHint) && Path.IsPathFullyQualified(source))
				artistHint = Path.GetFileName(Path.GetDirectoryName(source));

			var match = lookup.FindTrack(title, artistHint, cancellationToken);
			if (match.Artist == null)
				return credits;

			return credits with
			{
				Artist = string.IsNullOrEmpty(credits.Artist) ? match.Artist : credits.Artist,
				Title = title,
				Album = string.IsNullOrEmpty(credits.Album) ? match.Album : credits.Album,
				Year = match.Year
			};
		}

		private static string FormatMetadataName(string originalName, string artist, string title)
		{
			string displayTitle = string.IsNullOrEmpty(title) ? originalName : title;
			return string.IsNullOrEmpty(artist) ? displayTitle : $"{artist} - {displayTitle}";
		}

		private static string SanitizeOutputName(string name)
		{
			name ??= string.Empty;
			foreach (char invalid in Path.GetInvalidFileNameChars())
				name = name.Replace(invalid, '_');

			name = name.Trim().TrimEnd('.');
			if (name.Length > 160)
			{
				int length = char.IsHighSurrogate(name[159]) ? 159 : 160;
				name = name[..length].TrimEnd(' ', '.');
			}

			if (Regex.IsMatch(name, @"\A(?:CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])\s*(?:\.|\z)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
				name = "_" + name;

			return string.IsNullOrWhiteSpace(name) ? "Module" : name;
		}

		internal static string FindCredit(System.Collections.Generic.IEnumerable<string> credits, string labelPattern)
		{
			foreach (string credit in credits)
			{
				Match match = Regex.Match(credit ?? string.Empty, @"\A\s*[#*\-]*\s*(?:" + labelPattern + @")\s*(.+?)\s*\z",
					RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
				if (match.Success && match.Groups[1].Value.Any(char.IsLetterOrDigit))
					return match.Groups[1].Value.Trim();
			}

			return string.Empty;
		}

		private void WriteWave(ISampleSaverAgent saver, string directory, string name, ExportCredits credits, int? bitrate, bool jointStereo, int? frameLimit, bool extendLoop, int fadeStartSeconds, int fadeSeconds, CancellationToken cancellationToken)
		{
			string temporaryFile = Path.Combine(directory, $".{Guid.NewGuid():N}.wav.tmp");
			string encodedFile = temporaryFile + ".mp3";
			try
			{
				var format = new SaveSampleFormatInfo(16, Channels, Frequency, 0, 0, credits.Title, credits.Artist);
				try
				{
					if (!saver.InitSaver(format, out string error))
						throw new InvalidOperationException(error);

					using var file = new FileStream(temporaryFile, FileMode.CreateNew);
					saver.SaveHeader(file);
					byte[] buffer = new byte[FramesPerBuffer * Channels * OutputInfo.BytesPerSample];
					int[] samples = new int[FramesPerBuffer * Channels];
					int totalFrames = 0;
					bool retryingLoopBoundary = false;
					do
					{
						cancellationToken.ThrowIfCancellationRequested();
						int framesToRead = frameLimit.HasValue ? Math.Min(FramesPerBuffer, frameLimit.Value - totalFrames) : FramesPerBuffer;
						int frames = stream.Read(buffer, 0, framesToRead);
						if (frames == 0)
						{
							if (stream.HasEndReached && totalFrames > 0)
							{
								if (!extendLoop)
									break;

								if (!retryingLoopBoundary)
								{
									retryingLoopBoundary = true;
									continue;
								}
							}

							throw new InvalidOperationException("The module stopped producing audio.");
						}

						retryingLoopBoundary = false;
						int sampleCount = frames * Channels;
						MemoryMarshal.Cast<byte, int>(buffer.AsSpan(0, sampleCount * sizeof(int))).CopyTo(samples);
						saver.SaveData(file, samples, sampleCount);
						totalFrames += frames;

						if (!frameLimit.HasValue && totalFrames >= MaximumFrames && !stream.HasEndReached)
							throw new InvalidOperationException("The module did not end within 30 minutes of audio.");
					} while ((extendLoop || !stream.HasEndReached) && totalFrames < (frameLimit ?? MaximumFrames));

					saver.SaveTail(file);
				}
				finally
				{
					saver.CleanupSaver();
				}

				cancellationToken.ThrowIfCancellationRequested();
				if (bitrate.HasValue)
					EncodeMp3(temporaryFile, encodedFile, bitrate.Value, jointStereo, credits, fadeStartSeconds, extendLoop ? fadeSeconds : 0, cancellationToken);

				string extension = bitrate.HasValue ? "mp3" : "wav";
				string completedFile = bitrate.HasValue ? encodedFile : temporaryFile;
				cancellationToken.ThrowIfCancellationRequested();
				for (int suffix = 1; ; suffix++)
				{
					string fileName = suffix == 1 ? $"{name}.{extension}" : $"{name} ({suffix}).{extension}";
					string destination = Path.Combine(directory, fileName);
					try
					{
						File.Move(completedFile, destination);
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
				File.Delete(encodedFile);
			}
		}

		private static void EncodeMp3(string input, string output, int bitrate, bool jointStereo, ExportCredits credits, int fadeStartSeconds, int fadeSeconds, CancellationToken cancellationToken)
		{
			var start = new ProcessStartInfo
			{
				FileName = "ffmpeg.exe",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardError = true
			};
			foreach (string argument in new[] { "-nostdin", "-hide_banner", "-loglevel", "error", "-n", "-i", input,
				"-c:a", "libmp3lame", "-b:a", FormattableString.Invariant($"{bitrate}k"), "-joint_stereo", jointStereo ? "1" : "0" })
				start.ArgumentList.Add(argument);

			foreach (var (tag, value) in new[] { ("title", credits.Title), ("artist", credits.Artist), ("album", credits.Album), ("date", credits.Year) })
			{
				if (!string.IsNullOrWhiteSpace(value))
				{
					start.ArgumentList.Add("-metadata");
					start.ArgumentList.Add(tag + "=" + value);
				}
			}

			if (fadeSeconds > 0)
			{
				start.ArgumentList.Add("-af");
				start.ArgumentList.Add(FormattableString.Invariant($"afade=t=out:st={fadeStartSeconds}:d={fadeSeconds}"));
			}

			start.ArgumentList.Add(output);

			using var process = new Process { StartInfo = start };
			try
			{
				process.Start();
			}
			catch (System.ComponentModel.Win32Exception ex)
			{
				throw new InvalidOperationException("MP3 export requires FFmpeg with libmp3lame on your PATH.", ex);
			}

			var errors = process.StandardError.ReadToEndAsync();
			try
			{
				process.WaitForExitAsync(cancellationToken).GetAwaiter().GetResult();
			}
			catch (OperationCanceledException)
			{
				try { process.Kill(); }
				catch (InvalidOperationException) { }
				process.WaitForExit();
				throw;
			}

			string message = errors.GetAwaiter().GetResult();
			if (process.ExitCode != 0)
				throw new InvalidOperationException($"FFmpeg could not encode the MP3: {message.Trim()}");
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
