using System;
using Polycode.NostalgicPlayer.Client.GuiPlayer.Containers.Settings;
using Polycode.NostalgicPlayer.Controls.Theme;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private IThemeManager captionThemeManager;
		private ThemeSettings captionThemeSettings;

		/// <inheritdoc />
		protected override bool ShowThemeCaptionButtons => captionThemeManager != null;

		/// <inheritdoc />
		protected override void SetCaptionThemeMode(bool dark)
		{
			Guid theme = RetroThemes.GetVariant(captionThemeManager.CurrentTheme.Id, dark);
			captionThemeManager.SwitchTheme(theme);
			captionThemeSettings.ActiveTheme = theme;
			userSettings.SaveSettings();
		}

		private void UpdatePlaylistTreeTheme(object sender, EventArgs e)
		{
			var colors = captionThemeManager.CurrentTheme.ModuleListColors;
			playlistTree.BackColor = colors.BackgroundColor;
			playlistTree.ForeColor = colors.NormalItemTextColor;
		}
	}
}
