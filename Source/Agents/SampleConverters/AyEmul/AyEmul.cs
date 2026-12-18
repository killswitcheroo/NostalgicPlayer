using System;
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Polycode.NostalgicPlayer.Kit.Bases;
using Polycode.NostalgicPlayer.Kit.Containers;
using Polycode.NostalgicPlayer.Kit.Interfaces;
using Polycode.NostalgicPlayer.Kit.Streams;

[assembly: Guid("81845958-FE4E-4488-A712-1F879916BBA3")]

namespace Polycode.NostalgicPlayer.Agent.SampleConverter.AyEmul
{
	public class AyEmul : AgentBase
	{
		public override string Name => "AY Emul";
		public override string Description => "Plays ZX Spectrum and Amstrad CPC ZXAYEMUL music using FFmpeg with libgme.";
		public override AgentSupportInfo[] AgentInformation =>
		[
			new AgentSupportInfo("ZXAYEMUL", Description, Guid.Parse("E1AE2271-0626-424D-A2BB-CDAE5781CC9C"))
		];

		public override IAgentWorker CreateInstance(Guid typeId) => new AyEmulLoader();
	}

	internal sealed class AyEmulLoader : ISampleLoaderAgent
	{
		private const int SampleRate = 44100;
		private const int DecodeTimeoutMs = 20000;
		private const int DefaultDurationSeconds = 150;
		private FileStream pcm;
		private DirectoryInfo temporaryDirectory;
		private byte[] readBuffer = [];

		public string[] FileExtensions => ["ay", "emul"];

		public AgentResult Identify(ModuleStream moduleStream)
		{
			Span<byte> signature = stackalloc byte[8];
			moduleStream.Position = 0;
			return moduleStream.ReadAtLeast(signature, signature.Length, false) == signature.Length &&
				signature.SequenceEqual("ZXAYEMUL"u8) ? AgentResult.Ok : AgentResult.Unknown;
		}

		public bool InitLoader(out string errorMessage)
		{
			errorMessage = null;
			return true;
		}

		public bool LoadHeader(ModuleStream moduleStream, out LoadSampleFormatInfo formatInfo, out string errorMessage)
		{
			CleanupLoader();
			formatInfo = null;
			try
			{
				(int track, double duration) = ReadPlaybackRange(moduleStream);
				temporaryDirectory = Directory.CreateTempSubdirectory("TrackerAmp-ay-");
				string input = Path.Combine(temporaryDirectory.FullName, "source.ay");
				string output = Path.Combine(temporaryDirectory.FullName, "audio.pcm");
				moduleStream.Position = 0;
				using (FileStream source = File.Create(input))
					moduleStream.CopyTo(source);

				var startInfo = new ProcessStartInfo
				{
					FileName = "ffmpeg.exe",
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardError = true
				};
				foreach (string argument in new[] { "-nostdin", "-v", "error", "-f", "libgme", "-track_index",
					track.ToString(CultureInfo.InvariantCulture), "-i", input, "-map", "0:a:0",
					"-t", duration.ToString(CultureInfo.InvariantCulture), "-ar", SampleRate.ToString(CultureInfo.InvariantCulture),
					"-ac", "2", "-f", "s16le", output })
					startInfo.ArgumentList.Add(argument);

				using Process decoder = Process.Start(startInfo);
				var diagnostic = decoder.StandardError.ReadToEndAsync();
				if (!decoder.WaitForExit(DecodeTimeoutMs))
				{
					decoder.Kill(entireProcessTree: true);
					decoder.WaitForExit();
					throw new IOException("FFmpeg timed out while decoding the AY file.");
				}

				if (decoder.ExitCode != 0)
					throw new IOException(diagnostic.GetAwaiter().GetResult().Trim());

				File.Delete(input);
				pcm = new FileStream(output, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
					bufferSize: 4096, FileOptions.DeleteOnClose);
				if (pcm.Length == 0 || pcm.Length % 4 != 0)
					throw new IOException("FFmpeg returned no complete stereo audio frames.");

				formatInfo = new LoadSampleFormatInfo { Bits = 16, Channels = 2, Frequency = SampleRate };
				errorMessage = null;
				return true;
			}
			catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or Win32Exception)
			{
				CleanupLoader();
				errorMessage = "AY playback requires FFmpeg with libgme on PATH. " + error.Message;
				return false;
			}
		}

		private static (int Track, double Duration) ReadPlaybackRange(ModuleStream stream)
		{
			// ZXAYEMUL offsets are relative to the location of each offset field.
			Span<byte> header = stackalloc byte[20];
			stream.Position = 0;
			stream.ReadExactly(header);
			int track = header[17] <= header[16] ? header[17] : 0;
			int songTable = 18 + BinaryPrimitives.ReadInt16BigEndian(header[18..]);
			int songDataPointer = songTable + track * 4 + 2;
			if (songDataPointer < header.Length || songDataPointer + 2 > stream.Length)
				throw new InvalidDataException("Invalid AY song table.");

			Span<byte> field = stackalloc byte[2];
			stream.Position = songDataPointer;
			stream.ReadExactly(field);
			int lengthOffset = songDataPointer + BinaryPrimitives.ReadInt16BigEndian(field) + 4;
			if (lengthOffset < header.Length || lengthOffset + 2 > stream.Length)
				throw new InvalidDataException("Invalid AY song data.");

			stream.Position = lengthOffset;
			stream.ReadExactly(field);
			int frames = BinaryPrimitives.ReadUInt16BigEndian(field);
			return (track, frames == 0 ? DefaultDurationSeconds : frames / 50.0);
		}

		public void CleanupLoader()
		{
			pcm?.Dispose();
			pcm = null;
			if (temporaryDirectory != null)
			{
				try
				{
					temporaryDirectory.Delete(recursive: true);
				}
				catch (IOException)
				{
					// Another process may still be closing a temporary file.
				}
				catch (UnauthorizedAccessException)
				{
					// A temporary file that cannot be removed must not interrupt playback.
				}
				temporaryDirectory = null;
			}
		}

		public int LoadData(ModuleStream moduleStream, int[] buffer, int length, LoadSampleFormatInfo formatInfo)
		{
			int byteCount = length * sizeof(short);
			if (readBuffer.Length < byteCount)
				readBuffer = new byte[byteCount];

			int samples = pcm.ReadAtLeast(readBuffer.AsSpan(0, byteCount), byteCount, false) / sizeof(short);
			for (int index = 0; index < samples; index++)
				buffer[index] = BinaryPrimitives.ReadInt16LittleEndian(readBuffer.AsSpan(index * sizeof(short))) << 16;
			return samples;
		}

		public long GetTotalSampleLength(LoadSampleFormatInfo formatInfo) => pcm.Length / sizeof(short);

		public void SetSamplePosition(ModuleStream moduleStream, long position, LoadSampleFormatInfo formatInfo)
			=> pcm.Position = Math.Clamp(position, 0, GetTotalSampleLength(formatInfo)) * sizeof(short);

		public bool GetInformationString(int line, out string description, out string value)
		{
			description = null;
			value = null;
			return false;
		}
	}
}
