/******************************************************************************/
/* This source, or parts thereof, may be used in any software as long the     */
/* license of NostalgicPlayer is keep. See the LICENSE file for more          */
/* information.                                                               */
/******************************************************************************/
using System;
using System.Collections.Generic;
using Polycode.NostalgicPlayer.Controls.Theme.External.Controls;
using Polycode.NostalgicPlayer.Controls.Theme.External.Models;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces.Controls;
using Polycode.NostalgicPlayer.Controls.Theme.Standard;

namespace Polycode.NostalgicPlayer.Controls.Theme.External
{
	/// <summary>
	/// A theme read from an external theme file. Colors not found in
	/// the file are taken from the standard theme
	/// </summary>
	public class ExternalTheme : ITheme, IDisposable
	{
		private ITheme fallbackTheme;
		private StandardFonts customFonts;

		/********************************************************************/
		/// <summary>
		/// Constructor
		/// </summary>
		/********************************************************************/
		internal ExternalTheme(ThemeFileModel model, ITheme fallback = null, StandardFonts fonts = null, bool isInternal = false)
		{
			fallbackTheme = fallback ?? new StandardTheme();
			customFonts = fonts;
			IsInternal = isInternal;

			Id = model.Id.Value;
			Name = model.Name;
			Description = model.Description ?? string.Empty;

			Dictionary<string, Dictionary<string, string>> colors = MakeCaseInsensitive(model.Colors);

			ImageColors = new ExternalImageColors(MakeCaseInsensitive(model.ImageColors), fallbackTheme.ImageColors);
			FormColors = new ExternalFormColors(colors.GetValueOrDefault(nameof(ITheme.FormColors)), fallbackTheme.FormColors);
			BoxColors = new ExternalBoxColors(colors.GetValueOrDefault(nameof(ITheme.BoxColors)), fallbackTheme.BoxColors);
			GroupBoxColors = new ExternalGroupBoxColors(colors.GetValueOrDefault(nameof(ITheme.GroupBoxColors)), fallbackTheme.GroupBoxColors);
			ButtonColors = new ExternalButtonColors(colors.GetValueOrDefault(nameof(ITheme.ButtonColors)), fallbackTheme.ButtonColors);
			CheckBoxColors = new ExternalCheckBoxColors(colors.GetValueOrDefault(nameof(ITheme.CheckBoxColors)), fallbackTheme.CheckBoxColors);
			RadioButtonColors = new ExternalRadioButtonColors(colors.GetValueOrDefault(nameof(ITheme.RadioButtonColors)), fallbackTheme.RadioButtonColors);
			ComboBoxColors = new ExternalComboBoxColors(colors.GetValueOrDefault(nameof(ITheme.ComboBoxColors)), fallbackTheme.ComboBoxColors);
			ListBoxColors = new ExternalListBoxColors(colors.GetValueOrDefault(nameof(ITheme.ListBoxColors)), fallbackTheme.ListBoxColors);
			TextBoxColors = new ExternalTextBoxColors(colors.GetValueOrDefault(nameof(ITheme.TextBoxColors)), fallbackTheme.TextBoxColors);
			RichTextViewColors = new ExternalRichTextViewColors(colors.GetValueOrDefault(nameof(ITheme.RichTextViewColors)), fallbackTheme.RichTextViewColors);
			DataGridViewColors = new ExternalDataGridViewColors(colors.GetValueOrDefault(nameof(ITheme.DataGridViewColors)), fallbackTheme.DataGridViewColors);
			ScrollBarColors = new ExternalScrollBarColors(colors.GetValueOrDefault(nameof(ITheme.ScrollBarColors)), fallbackTheme.ScrollBarColors);
			TabColors = new ExternalTabColors(colors.GetValueOrDefault(nameof(ITheme.TabColors)), fallbackTheme.TabColors);
			LabelColors = new ExternalLabelColors(colors.GetValueOrDefault(nameof(ITheme.LabelColors)), fallbackTheme.LabelColors);
			SeparatorColors = new ExternalSeparatorColors(colors.GetValueOrDefault(nameof(ITheme.SeparatorColors)), fallbackTheme.SeparatorColors);
			ModuleListColors = new ExternalModuleListColors(colors.GetValueOrDefault(nameof(ITheme.ModuleListColors)), fallbackTheme.ModuleListColors);
			TrackBarColors = new ExternalTrackBarColors(colors.GetValueOrDefault(nameof(ITheme.TrackBarColors)), fallbackTheme.TrackBarColors);
			ProgressBarColors = new ExternalProgressBarColors(colors.GetValueOrDefault(nameof(ITheme.ProgressBarColors)), fallbackTheme.ProgressBarColors);
			MenuStripColors = new ExternalMenuStripColors(colors.GetValueOrDefault(nameof(ITheme.MenuStripColors)), fallbackTheme.MenuStripColors);
			BreadcrumbColors = new ExternalBreadcrumbColors(colors.GetValueOrDefault(nameof(ITheme.BreadcrumbColors)), fallbackTheme.BreadcrumbColors);
		}



		/********************************************************************/
		/// <summary>
		/// Cleanup
		/// </summary>
		/********************************************************************/
		public void Dispose()
		{
			(fallbackTheme as IDisposable)?.Dispose();
			customFonts?.Dispose();
			fallbackTheme = null;
			customFonts = null;
		}



		/********************************************************************/
		/// <summary>
		/// Return all the control colors from the given theme, so they can
		/// be stored in a theme file
		/// </summary>
		/********************************************************************/
		internal static Dictionary<string, Dictionary<string, string>> GetColors(ITheme theme)
		{
			return new Dictionary<string, Dictionary<string, string>>
			{
				[nameof(ITheme.FormColors)] = ExternalFormColors.ToDictionary(theme.FormColors),
				[nameof(ITheme.BoxColors)] = ExternalBoxColors.ToDictionary(theme.BoxColors),
				[nameof(ITheme.GroupBoxColors)] = ExternalGroupBoxColors.ToDictionary(theme.GroupBoxColors),
				[nameof(ITheme.ButtonColors)] = ExternalButtonColors.ToDictionary(theme.ButtonColors),
				[nameof(ITheme.CheckBoxColors)] = ExternalCheckBoxColors.ToDictionary(theme.CheckBoxColors),
				[nameof(ITheme.RadioButtonColors)] = ExternalRadioButtonColors.ToDictionary(theme.RadioButtonColors),
				[nameof(ITheme.ComboBoxColors)] = ExternalComboBoxColors.ToDictionary(theme.ComboBoxColors),
				[nameof(ITheme.ListBoxColors)] = ExternalListBoxColors.ToDictionary(theme.ListBoxColors),
				[nameof(ITheme.TextBoxColors)] = ExternalTextBoxColors.ToDictionary(theme.TextBoxColors),
				[nameof(ITheme.RichTextViewColors)] = ExternalRichTextViewColors.ToDictionary(theme.RichTextViewColors),
				[nameof(ITheme.DataGridViewColors)] = ExternalDataGridViewColors.ToDictionary(theme.DataGridViewColors),
				[nameof(ITheme.ScrollBarColors)] = ExternalScrollBarColors.ToDictionary(theme.ScrollBarColors),
				[nameof(ITheme.TabColors)] = ExternalTabColors.ToDictionary(theme.TabColors),
				[nameof(ITheme.LabelColors)] = ExternalLabelColors.ToDictionary(theme.LabelColors),
				[nameof(ITheme.SeparatorColors)] = ExternalSeparatorColors.ToDictionary(theme.SeparatorColors),
				[nameof(ITheme.ModuleListColors)] = ExternalModuleListColors.ToDictionary(theme.ModuleListColors),
				[nameof(ITheme.TrackBarColors)] = ExternalTrackBarColors.ToDictionary(theme.TrackBarColors),
				[nameof(ITheme.ProgressBarColors)] = ExternalProgressBarColors.ToDictionary(theme.ProgressBarColors),
				[nameof(ITheme.MenuStripColors)] = ExternalMenuStripColors.ToDictionary(theme.MenuStripColors),
				[nameof(ITheme.BreadcrumbColors)] = ExternalBreadcrumbColors.ToDictionary(theme.BreadcrumbColors)
			};
		}



		/********************************************************************/
		/// <summary>
		/// Returns a unique ID for the theme
		/// </summary>
		/********************************************************************/
		public Guid Id { get; }



		/********************************************************************/
		/// <summary>
		/// Indicate if this theme is internal or external
		/// </summary>
		/********************************************************************/
		public bool IsInternal { get; }



		/********************************************************************/
		/// <summary>
		/// Returns the name for the theme
		/// </summary>
		/********************************************************************/
		public string Name { get; }



		/********************************************************************/
		/// <summary>
		/// Returns a description for the theme
		/// </summary>
		/********************************************************************/
		public string Description { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of standard fonts
		/// </summary>
		/********************************************************************/
		public IFonts StandardFonts => customFonts ?? fallbackTheme.StandardFonts;



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by images
		/// </summary>
		/********************************************************************/
		public IImageColors ImageColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by forms
		/// </summary>
		/********************************************************************/
		public IFormColors FormColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by boxes
		/// </summary>
		/********************************************************************/
		public IBoxColors BoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by group boxes
		/// </summary>
		/********************************************************************/
		public IGroupBoxColors GroupBoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by buttons
		/// </summary>
		/********************************************************************/
		public IButtonColors ButtonColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by check boxes
		/// </summary>
		/********************************************************************/
		public ICheckBoxColors CheckBoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by radio buttons
		/// </summary>
		/********************************************************************/
		public IRadioButtonColors RadioButtonColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by combo boxes
		/// </summary>
		/********************************************************************/
		public IComboBoxColors ComboBoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by list boxes
		/// </summary>
		/********************************************************************/
		public IListBoxColors ListBoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by text boxes
		/// </summary>
		/********************************************************************/
		public ITextBoxColors TextBoxColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by RichText views
		/// </summary>
		/********************************************************************/
		public IRichTextViewColors RichTextViewColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by DataGridView
		/// </summary>
		/********************************************************************/
		public IDataGridViewColors DataGridViewColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by scroll bars
		/// </summary>
		/********************************************************************/
		public IScrollBarColors ScrollBarColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by tab controls
		/// </summary>
		/********************************************************************/
		public ITabColors TabColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by label controls
		/// </summary>
		/********************************************************************/
		public ILabelColors LabelColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by separator controls
		/// </summary>
		/********************************************************************/
		public ISeparatorColors SeparatorColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by module list control
		/// </summary>
		/********************************************************************/
		public IModuleListColors ModuleListColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by track bars
		/// </summary>
		/********************************************************************/
		public ITrackBarColors TrackBarColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by progress bars
		/// </summary>
		/********************************************************************/
		public IProgressBarColors ProgressBarColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by menu strips
		/// </summary>
		/********************************************************************/
		public IMenuStripColors MenuStripColors { get; }



		/********************************************************************/
		/// <summary>
		/// Return a collection of colors used by breadcrumb controls
		/// </summary>
		/********************************************************************/
		public IBreadcrumbColors BreadcrumbColors { get; }

		#region Private methods
		/********************************************************************/
		/// <summary>
		/// Copy the given dictionary into a new one where the keys are case
		/// insensitive
		/// </summary>
		/********************************************************************/
		private static Dictionary<string, Dictionary<string, string>> MakeCaseInsensitive(Dictionary<string, Dictionary<string, string>> collections)
		{
			Dictionary<string, Dictionary<string, string>> result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

			if (collections != null)
			{
				foreach (KeyValuePair<string, Dictionary<string, string>> pair in collections)
					result[pair.Key] = pair.Value;
			}

			return result;
		}
		#endregion
	}
}
