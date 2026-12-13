/******************************************************************************/
/* This source, or parts thereof, may be used in any software as long the     */
/* license of NostalgicPlayer is keep. See the LICENSE file for more          */
/* information.                                                               */
/******************************************************************************/
using System;
using System.Drawing;
using Polycode.NostalgicPlayer.Controls.Theme.Interfaces;

namespace Polycode.NostalgicPlayer.Controls.Theme
{
	/// <summary>
	/// Returns a collection of standard fonts
	/// </summary>
	internal class StandardFonts : IFonts, IDisposable
	{
		private Font regularFont;
		private Font monospaceFont;
		private Font tabFont;
		private Font groupFont;

		/********************************************************************/
		/// <summary>
		/// Constructor
		/// </summary>
		/********************************************************************/
		public StandardFonts(string family = "Microsoft Sans Serif", string monospace = "Lucida Console",
			float regularSize = 8.0f, FontFamily privateFamily = null)
		{
			regularFont = MakeFont(family, regularSize);
			monospaceFont = MakeFont(monospace, regularSize);
			tabFont = MakeFont(family, Math.Max(10.0f, regularSize));
			groupFont = MakeFont(family, Math.Max(9.0f, regularSize));

			Font MakeFont(string name, float size)
			{
				return privateFamily == null
					? new Font(name, size, FontStyle.Regular, GraphicsUnit.Point)
					: new Font(privateFamily, size, FontStyle.Regular, GraphicsUnit.Point);
			}
		}



		/********************************************************************/
		/// <summary>
		/// Cleanup
		/// </summary>
		/********************************************************************/
		public void Dispose()
		{
			regularFont.Dispose();
			monospaceFont.Dispose();
			tabFont.Dispose();
			groupFont.Dispose();

			regularFont = null;
			monospaceFont = null;
			tabFont = null;
			groupFont = null;
		}



		/********************************************************************/
		/// <summary>
		/// 
		/// </summary>
		/********************************************************************/
		public Font FormTitleFont => regularFont;



		/********************************************************************/
		/// <summary>
		/// 
		/// </summary>
		/********************************************************************/
		public Font RegularFont => regularFont;



		/********************************************************************/
		/// <summary>
		/// 
		/// </summary>
		/********************************************************************/
		public Font MonospaceFont => monospaceFont;



		/********************************************************************/
		/// <summary>
		/// 
		/// </summary>
		/********************************************************************/
		public Font TabFont => tabFont;



		/********************************************************************/
		/// <summary>
		/// 
		/// </summary>
		/********************************************************************/
		public Font GroupFont => groupFont;
	}
}
