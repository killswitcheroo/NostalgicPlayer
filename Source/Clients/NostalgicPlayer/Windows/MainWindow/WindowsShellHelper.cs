/******************************************************************************/
/* This source, or parts thereof, may be used in any software as long the     */
/* license of NostalgicPlayer is keep. See the LICENSE file for more          */
/* information.                                                               */
/******************************************************************************/
using System;
using System.Diagnostics;
using System.IO;

namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows
{
	/// <summary>
	/// Helper class for Windows shell operations
	/// </summary>
	internal static class WindowsShellHelper
	{
		/********************************************************************/
		/// <summary>
		/// Open File Explorer and select the given file
		/// </summary>
		/********************************************************************/
		public static void ShowInFileExplorer(string fileName)
		{
			Process.Start("explorer.exe", $"/select,\"{fileName}\"");
		}



		/********************************************************************/
		/// <summary>
		/// Show the Windows properties dialog for the given file
		/// </summary>
		/********************************************************************/
		public static void ShowProperties(string fileName)
		{
			dynamic folderItem = GetShellItem(fileName);
			if (folderItem == null)
				throw new FileNotFoundException(null, fileName);

			folderItem.InvokeVerb("properties");
		}



		/********************************************************************/
		/// <summary>
		/// Resolve a shell shortcut to its target path
		/// </summary>
		/********************************************************************/
		public static string ResolveShortcut(string fileName)
		{
			dynamic folderItem = GetShellItem(fileName);
			if ((folderItem == null) || !folderItem.IsLink)
				return fileName;

			dynamic link = folderItem.GetLink;
			return link.Path;
		}



		private static object GetShellItem(string fileName)
		{
			// Bind to the Windows Shell at runtime so builds do not need a COM type library importer.
			dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application", throwOnError: true));
			dynamic folder = shell.NameSpace(Path.GetDirectoryName(fileName));
			return folder?.ParseName(Path.GetFileName(fileName));
		}
	}
}
