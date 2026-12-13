using System.Drawing;

namespace Polycode.NostalgicPlayer.Controls.Images
{
	// Original 8-by-8 control glyphs drawn as character cells.
	internal static class CommodoreControlGlyphs
	{
		internal static Bitmap Create(string name, Color color)
		{
			(string[] Rows, bool Mirror) glyph = name switch
			{
				"Play" => (["#.......", "###.....", "#####...", "#######.", "#######.", "#####...", "###.....", "#......."], false),
				"Pause" => (["##..##..", "##..##..", "##..##..", "##..##..", "##..##..", "##..##..", "##..##..", "##..##.."], false),
				"Eject" => (["...##...", "..####..", ".######.", "########", "........", "########", "########", "........"], false),
				"NextModule" => (["#.....##", "##....##", "####..##", "########", "########", "####..##", "##....##", "#.....##"], false),
				"PreviousModule" => (["#.....##", "##....##", "####..##", "########", "########", "####..##", "##....##", "#.....##"], true),
				"NextSong" => (["#.......", "###.....", "#####...", "#######.", "#####...", "###.....", "#.......", "######.."], false),
				"PreviousSong" => (["#.......", "###.....", "#####...", "#######.", "#####...", "###.....", "#.......", "######.."], true),
				"FastForward" => (["#...#...", "##..##..", "###.###.", "########", "########", "###.###.", "##..##..", "#...#..."], false),
				"FastRewind" => (["#...#...", "##..##..", "###.###.", "########", "########", "###.###.", "##..##..", "#...#..."], true),
				"Add" => (["...##...", "...##...", "...##...", "########", "########", "...##...", "...##...", "...##..."], false),
				"Remove" => (["........", "........", "........", "########", "########", "........", "........", "........"], false),
				"Disk" => (["#######.", "#.#.####", "#.#.####", "########", "#......#", "#.####.#", "#......#", "########"], false),
				_ => (null, false)
			};

			var (rows, mirror) = glyph;
			if (rows == null)
				return null;

			var bitmap = new Bitmap(20, 20);
			using Graphics graphics = Graphics.FromImage(bitmap);
			using var brush = new SolidBrush(color);
			for (int y = 0; y < 8; y++)
			{
				for (int x = 0; x < 8; x++)
				{
					if (rows[y][x] == '#')
						graphics.FillRectangle(brush, 2 + (mirror ? 7 - x : x) * 2, 2 + y * 2, 2, 2);
				}
			}

			return bitmap;
		}
	}
}
