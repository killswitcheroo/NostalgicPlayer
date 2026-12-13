using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Services
{
	internal sealed class DemozooMetadataLookup
	{
		private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
		{
			BaseAddress = new Uri("https://demozoo.org/api/v1/"),
			Timeout = TimeSpan.FromSeconds(5),
			MaxResponseContentBufferSize = 1024 * 1024
		};

		private readonly string apiKey;
		private readonly HttpClient client;

		internal DemozooMetadataLookup(string apiKey, HttpClient client)
		{
			this.apiKey = apiKey;
			this.client = client;
		}

		internal static DemozooMetadataLookup FromSettings(string settingsPath)
		{
			try
			{
				string file = Path.Combine(settingsPath, "TrackerAmp-Demozoo.txt");
				if (!File.Exists(file) || new FileInfo(file).Length > 4096)
					return null;

				string key = File.ReadLines(file).Select(line => line.Trim())
					.FirstOrDefault(line => line.Length != 0 && !line.StartsWith('#'));
				return key == null || key.Any(char.IsWhiteSpace) ? null : new DemozooMetadataLookup(key, Client);
			}
			catch (IOException)
			{
				return null;
			}
			catch (UnauthorizedAccessException)
			{
				return null;
			}
		}

		internal (string Artist, string Album, string Year) FindTrack(string title, string artist, CancellationToken cancellationToken)
		{
			if (string.IsNullOrWhiteSpace(title) || title.Length > 250 || string.IsNullOrWhiteSpace(artist))
				return default;

			try
			{
				var listing = Get<ProductionList>($"productions/?format=json&title={Uri.EscapeDataString(title)}", cancellationToken);
				if (listing?.Results == null || !string.IsNullOrEmpty(listing.Next))
					return default;

				var matches = listing.Results
					.Where(record => record.Id > 0 && record.Supertype == "music" && EqualsCredit(record.Title, title))
					.SelectMany(record => (record.Authors ?? [])
						.Where(nick => nick.Releaser?.IsGroup == false && (EqualsCredit(nick.Name, artist) || EqualsCredit(nick.Releaser.Name, artist)))
						.Select(nick => (record.Id, nick.Name)))
					.Distinct().Take(2).ToArray();
				if (matches.Length != 1)
					return default;

				var detail = Get<Production>($"productions/{matches[0].Id}/?format=json", cancellationToken);
				if (detail?.Id != matches[0].Id)
					return default;

				string album = UniqueTitle((detail.SoundtrackAppearances ?? []).Select(production => production.Title));
				if ((detail.SoundtrackAppearances?.Length ?? 0) == 0)
					album = UniqueTitle((detail.CompetitionPlacings ?? []).Select(placing => placing.Competition?.Name));

				string date = detail.ReleaseDate;
				string year = date?.Length >= 4 && date.Take(4).All(char.IsAsciiDigit) ? date[..4] : null;
				return (matches[0].Name?.Trim(), album, year);
			}
			catch (HttpRequestException)
			{
				return default;
			}
			catch (JsonException)
			{
				return default;
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				return default;
			}
		}

		private T Get<T>(string path, CancellationToken cancellationToken)
		{
			using var request = new HttpRequestMessage(HttpMethod.Get, path);
			request.Headers.Authorization = new AuthenticationHeaderValue("Api-Key", apiKey);
			request.Headers.UserAgent.ParseAdd("TrackerAmp");
			using var response = client.SendAsync(request, cancellationToken).GetAwaiter().GetResult();
			if (!response.IsSuccessStatusCode)
				return default;

			using Stream body = response.Content.ReadAsStream(cancellationToken);
			return JsonSerializer.Deserialize<T>(body);
		}

		private static bool EqualsCredit(string left, string right) =>
			!string.IsNullOrWhiteSpace(left) && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

		private static string UniqueTitle(System.Collections.Generic.IEnumerable<string> names)
		{
			string[] unique = names.Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name.Trim())
				.Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
			return unique.Length == 1 ? unique[0] : null;
		}

		private sealed record ProductionList(Production[] Results, string Next)
		{
			[JsonPropertyName("results")] public Production[] Results { get; init; } = Results;
			[JsonPropertyName("next")] public string Next { get; init; } = Next;
		}

		private sealed class Production
		{
			[JsonPropertyName("id")] public int Id { get; init; }
			[JsonPropertyName("title")] public string Title { get; init; }
			[JsonPropertyName("supertype")] public string Supertype { get; init; }
			[JsonPropertyName("author_nicks")] public Nick[] Authors { get; init; }
			[JsonPropertyName("release_date")] public string ReleaseDate { get; init; }
			[JsonPropertyName("appearances_as_soundtrack")] public Production[] SoundtrackAppearances { get; init; }
			[JsonPropertyName("competition_placings")] public CompetitionPlacing[] CompetitionPlacings { get; init; }
		}

		private sealed class Nick
		{
			[JsonPropertyName("name")] public string Name { get; init; }
			[JsonPropertyName("releaser")] public Releaser Releaser { get; init; }
		}

		private sealed class Releaser
		{
			[JsonPropertyName("name")] public string Name { get; init; }
			[JsonPropertyName("is_group")] public bool? IsGroup { get; init; }
		}

		private sealed class CompetitionPlacing
		{
			[JsonPropertyName("competition")] public ProductionCompetition Competition { get; init; }
		}

		private sealed class ProductionCompetition
		{
			[JsonPropertyName("name")] public string Name { get; init; }
		}
	}
}
