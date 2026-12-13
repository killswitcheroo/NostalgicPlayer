using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using Polycode.NostalgicPlayer.Controls.Theme.Dark;
using Polycode.NostalgicPlayer.Controls.Theme.External;
using Polycode.NostalgicPlayer.Controls.Theme.External.Models;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces.Images;
using Polycode.NostalgicPlayer.Controls.Theme.Standard;

namespace Polycode.NostalgicPlayer.Controls.Theme
{
	/// <summary>Paired light and dark palettes inspired by tracker platforms.</summary>
	public static class RetroThemes
	{
		private sealed record Palette(string Name, Guid DarkId, Guid LightId, string Font, string FontFile, string Fallback, float FontSize,
			string DarkBackground, string DarkPanel, string DarkText, string DarkSelection, string DarkAccent,
			string LightBackground, string LightPanel, string LightText, string LightSelection, string LightAccent);

		private static readonly Palette[] Palettes =
		[
			new("Commodore 64", new("8d206994-98e9-4e4b-ad09-1d7384d738f0"), new("43962dff-77be-4bdb-92e9-559d608596b8"),
				"Silkscreen", "Silkscreen-Regular.ttf", "Consolas", 8.0f, "#1a1730", "#2a2449", "#ece6ff", "#493879", "#b9a2ff",
				"#ddd0ff", "#cfc1f6", "#251946", "#c0aaeb", "#593e9c"),
			new("Amiga", new("5e095ea1-5430-4cb0-9c30-72db3153a671"), new("8ee77177-a54a-4c64-b16b-3b4fe93ce81e"),
				"Pixelify Sans", "PixelifySans.ttf", "Tahoma", 9.0f, "#13212e", "#253b4c", "#e7eef5", "#3b5670", "#ffae58",
				"#e2e8ef", "#c9d7e5", "#182d43", "#b4c8db", "#a04404"),
			new("ZX Spectrum", new("6ddbcb35-c85c-472f-a2f5-cbe2d1165ceb"), new("7042b07f-a1a0-4b75-b78a-57cca96e0aa7"),
				"VT323", "VT323-Regular.ttf", "Courier New", 11.0f, "#15171c", "#272a31", "#f7f5fa", "#234451", "#50e9ee",
				"#f1f0ee", "#dce7e9", "#202126", "#c7e9eb", "#00676d")
		];

		// Keep the collection alive for the lifetime of the process. GDI+ uses its
		// FontFamily handles while TextRenderer uses the process-private GDI fonts.
		private static readonly PrivateFontCollection PrivateFonts = new();
		private static readonly Lazy<Dictionary<string, FontFamily>> RegisteredFonts = new(LoadFonts);

		internal static IEnumerable<ITheme> Create()
		{
			foreach (Palette palette in Palettes)
			{
				FontFamily family = RegisteredFonts.Value.GetValueOrDefault(palette.Font);
				yield return CreateVariant(palette, true, family);
				yield return CreateVariant(palette, false, family);
			}
		}

		private static Dictionary<string, FontFamily> LoadFonts()
		{
			const uint privateFont = 0x10;
			var loaded = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
			foreach (Palette palette in Palettes)
			{
				string path = Path.Combine(AppContext.BaseDirectory, "RetroFonts", palette.FontFile);
				if (!File.Exists(path) || AddFontResourceEx(path, privateFont, IntPtr.Zero) == 0)
					continue;

				try { PrivateFonts.AddFontFile(path); }
				catch (ArgumentException) { }
			}

			foreach (FontFamily family in PrivateFonts.Families)
				loaded[family.Name] = family;

			return loaded;
		}

		/// <summary>Return the matching variant, or the default theme for the requested mode.</summary>
		public static Guid GetVariant(Guid current, bool dark)
		{
			foreach (Palette palette in Palettes)
			{
				if (current == palette.DarkId || current == palette.LightId)
					return dark ? palette.DarkId : palette.LightId;
			}

			return dark ? DarkTheme.ThemeId : StandardTheme.ThemeId;
		}

		internal static bool UsesCommodoreGlyphs(Guid id) => id == Palettes[0].DarkId || id == Palettes[0].LightId;

		[DllImport("gdi32.dll", EntryPoint = "AddFontResourceExW", CharSet = CharSet.Unicode)]
		private static extern int AddFontResourceEx(string fileName, uint flags, IntPtr reserved);

		private static ITheme CreateVariant(Palette palette, bool dark, FontFamily family)
		{
			string background = dark ? palette.DarkBackground : palette.LightBackground;
			string panel = dark ? palette.DarkPanel : palette.LightPanel;
			string foreground = dark ? palette.DarkText : palette.LightText;
			string selection = dark ? palette.DarkSelection : palette.LightSelection;
			string accent = dark ? palette.DarkAccent : palette.LightAccent;
			string border = dark ? panel : selection;
			string mode = dark ? "Dark" : "Light";
			bool commodore = UsesCommodoreGlyphs(palette.DarkId);
			string cyan = commodore ? (dark ? "#78d9e3" : "#126774") : accent;
			string gold = commodore ? (dark ? "#e5d78a" : "#755500") : accent;
			string coral = commodore ? (dark ? "#ffa5b7" : "#9a3151") : accent;

			return new ExternalTheme(new ThemeFileModel
			{
				Id = dark ? palette.DarkId : palette.LightId,
				Name = $"{palette.Name} {mode}",
				Description = $"{mode} palette inspired by {palette.Name}.",
				ImageColors = new()
				{
					[nameof(IImageColors.MainColors)] = new()
					{
						["PlayColor"] = cyan, ["EjectColor"] = coral, ["PauseColor"] = gold,
						["PreviousModuleColor"] = accent, ["NextModuleColor"] = accent,
						["PreviousSongColor"] = cyan, ["NextSongColor"] = cyan,
						["FastRewindColor"] = gold, ["FastForwardColor"] = gold,
						["AddColor"] = cyan, ["RemoveColor"] = coral,
						["DiskColor"] = gold, ["ListColor"] = accent
					}
				},
				Colors = new()
				{
					[nameof(ITheme.FormColors)] = new()
					{
						["FormBackgroundColor"] = background,
						["ActivatedFormOuterColor"] = border,
						["ActivatedFormMiddleColor"] = panel,
						["ActivatedFormInnerStartColor"] = panel,
						["ActivatedFormInnerStopColor"] = background,
						["ActivatedWindowTitleColor"] = foreground,
						["DeactivatedFormInnerStartColor"] = panel,
						["DeactivatedFormInnerStopColor"] = background,
						["DeactivatedWindowTitleColor"] = foreground,
						["CaptionButtonHoverStartColor"] = selection,
						["CaptionButtonHoverStopColor"] = selection,
						["CaptionButtonPressStartColor"] = selection,
						["CaptionButtonPressStopColor"] = panel
					},
					[nameof(ITheme.MenuStripColors)] = new()
					{
						["MenuBarBackgroundColor"] = background,
						["NormalMenuBarItemBackgroundStartColor"] = background,
						["NormalMenuBarItemBackgroundStopColor"] = background,
						["NormalMenuBarItemTextColor"] = foreground,
						["HoverMenuBarItemBackgroundStartColor"] = selection,
						["HoverMenuBarItemBackgroundStopColor"] = selection,
						["HoverMenuBarItemTextColor"] = foreground,
						["NormalDropDownItemBackgroundStartColor"] = panel,
						["NormalDropDownItemBackgroundMiddleColor"] = panel,
						["NormalDropDownItemBackgroundStopColor"] = panel,
						["NormalDropDownItemTextColor"] = foreground
					},
					[nameof(ITheme.BoxColors)] = new() { ["BackgroundColor"] = panel, ["BorderColor"] = border },
					[nameof(ITheme.LabelColors)] = new() { ["TextColor"] = foreground },
					[nameof(ITheme.ButtonColors)] = new()
					{
						["NormalBorderColor"] = border,
						["NormalBackgroundStartColor"] = panel,
						["NormalBackgroundStopColor"] = background,
						["NormalTextColor"] = foreground,
						["HoverBorderColor"] = accent,
						["HoverBackgroundStartColor"] = selection,
						["HoverBackgroundStopColor"] = selection,
						["HoverTextColor"] = foreground
					},
					[nameof(ITheme.ModuleListColors)] = new()
					{
						["BackgroundColor"] = background,
						["DropLineColor"] = accent,
						["NormalItemBackgroundStartColor"] = background,
						["NormalItemBackgroundMiddleColor"] = background,
						["NormalItemBackgroundStopColor"] = background,
						["NormalItemTextColor"] = foreground,
						["NormalItemSubSongColor"] = accent,
						["SelectedItemBackgroundStartColor"] = selection,
						["SelectedItemBackgroundMiddleColor"] = selection,
						["SelectedItemBackgroundStopColor"] = selection,
						["SelectedItemTextColor"] = foreground
					},
					[nameof(ITheme.TabColors)] = new()
					{
						["SelectedTabBackgroundStartColor"] = selection,
						["SelectedTabBackgroundStopColor"] = panel,
						["SelectedTabTextColor"] = foreground,
						["NormalTabBackgroundStartColor"] = panel,
						["NormalTabBackgroundStopColor"] = background,
						["NormalTabTextColor"] = foreground
					},
					[nameof(ITheme.TrackBarColors)] = new()
					{
						["NormalTrackFillStartColor"] = accent,
						["NormalTrackFillStopColor"] = accent
					}
				}
			}, dark ? new DarkTheme() : new StandardTheme(), new StandardFonts(palette.Fallback, palette.Fallback, family == null ? 8.0f : palette.FontSize, family), isInternal: true);
		}
	}
}
