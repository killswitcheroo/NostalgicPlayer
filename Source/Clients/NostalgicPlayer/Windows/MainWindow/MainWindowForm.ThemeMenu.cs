using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Polycode.NostalgicPlayer.Client.GuiPlayer.Containers.Settings;
using Polycode.NostalgicPlayer.Controls.Menus;
using Polycode.NostalgicPlayer.Controls.Theme;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.MainWindow
{
	public partial class MainWindowForm
	{
		private void InitializeThemeMenuButtons(IThemeManager themeManager, ThemeSettings settings)
		{
			var toggle = CreateThemeMenuButton("Switch color mode");
			menuBar.ShowItemToolTips = true;
			menuBar.Items.Add(toggle);
			toggle.Click += (_, _) => SetThemeMode(!IsDarkTheme(themeManager.CurrentTheme));

			themeManager.AfterThemeChange += UpdateTheme;
			Disposed += (_, _) =>
			{
				themeManager.AfterThemeChange -= UpdateTheme;
				toggle.Image?.Dispose();
			};
			UpdateTheme(this, EventArgs.Empty);

			void SetThemeMode(bool useDark)
			{
				Guid id = RetroThemes.GetVariant(themeManager.CurrentTheme.Id, useDark);
				themeManager.SwitchTheme(id);
				settings.ActiveTheme = id;
				userSettings.SaveSettings();
			}

			void UpdateTheme(object sender, EventArgs args)
			{
				ITheme theme = themeManager.CurrentTheme;
				playlistTree.BackColor = theme.ModuleListColors.BackgroundColor;
				playlistTree.ForeColor = theme.ModuleListColors.NormalItemTextColor;
				playlistTree.Font = theme.StandardFonts.RegularFont;

				int width = Math.Max(50, TextRenderer.MeasureText("Export", theme.StandardFonts.RegularFont).Width + 12);
				int difference = width - exportWaveButton.Width;
				exportWaveButton.Width = width;
				listButtonsBox.Width += difference;
				listInfoBox.SetBounds(listInfoBox.Left + difference, listInfoBox.Top, listInfoBox.Width - difference, listInfoBox.Height);
				Color color = theme.MenuStripColors.NormalMenuBarItemTextColor;
				bool switchToDark = !IsDarkTheme(theme);
				string label = switchToDark ? "Switch to dark mode" : "Switch to light mode";
				toggle.Text = label;
				toggle.AccessibleName = label;
				toggle.ToolTipText = label;
				ReplaceImage(toggle, CreateModeGlyph(color, switchToDark));
			}
		}

		private static bool IsDarkTheme(ITheme theme)
		{
			if (theme.Id == RetroThemes.GetVariant(theme.Id, true))
				return true;

			return theme.Id != RetroThemes.GetVariant(theme.Id, false) &&
				theme.ModuleListColors.BackgroundColor.GetBrightness() < 0.5f;
		}

		private static NostalgicToolStripMenuItem CreateThemeMenuButton(string label)
		{
			return new NostalgicToolStripMenuItem(label)
			{
				Alignment = ToolStripItemAlignment.Right,
				AutoSize = false,
				Size = new Size(25, 20),
				AccessibleName = label,
				ToolTipText = label,
				DisplayStyle = ToolStripItemDisplayStyle.Image,
				ImageScaling = ToolStripItemImageScaling.None
			};
		}

		private static void ReplaceImage(ToolStripItem item, Bitmap bitmap)
		{
			Image previous = item.Image;
			item.Image = bitmap;
			previous?.Dispose();
		}

		private static Bitmap CreateModeGlyph(Color color, bool dark)
		{
			var bitmap = new Bitmap(16, 16);
			using Graphics graphics = Graphics.FromImage(bitmap);
			graphics.SmoothingMode = SmoothingMode.AntiAlias;

			if (dark)
			{
				using var path = new GraphicsPath();
				path.AddBezier(9, 2, 1, 2, 1, 13, 9, 13);
				path.AddBezier(9, 13, 12, 13, 14, 11, 14, 9);
				path.AddBezier(14, 9, 8, 12, 5, 6, 9, 2);
				path.CloseFigure();
				using var brush = new SolidBrush(color);
				graphics.FillPath(brush, path);
			}
			else
			{
				using var pen = new Pen(color, 1.2f);
				graphics.DrawEllipse(pen, 5, 5, 6, 6);
				for (int x = -1; x <= 1; x++)
				{
					for (int y = -1; y <= 1; y++)
					{
						if (x != 0 || y != 0)
							graphics.DrawLine(pen, 8 + x * 5, 8 + y * 5, 8 + x * 7, 8 + y * 7);
					}
				}
			}

			return bitmap;
		}
	}
}
