namespace Polycode.NostalgicPlayer.Client.GuiPlayer.Windows.SplashScreen
{
	partial class SplashScreenForm
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			layoutPanel = new System.Windows.Forms.TableLayoutPanel();
			wordmarkLabel = new System.Windows.Forms.Label();
			progressBar = new Polycode.NostalgicPlayer.Controls.Progress.NostalgicProgressBar();
			layoutPanel.SuspendLayout();
			SuspendLayout();
			// 
			// wordmarkLabel
			// 
			wordmarkLabel.Font = new System.Drawing.Font("Segoe UI", 32F, System.Drawing.FontStyle.Bold);
			wordmarkLabel.Dock = System.Windows.Forms.DockStyle.Fill;
			wordmarkLabel.Name = "wordmarkLabel";
			wordmarkLabel.Margin = System.Windows.Forms.Padding.Empty;
			wordmarkLabel.TabIndex = 0;
			wordmarkLabel.Text = "tramp.";
			wordmarkLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// progressBar
			// 
			progressBar.Dock = System.Windows.Forms.DockStyle.Fill;
			progressBar.Name = "progressBar";
			progressBar.Margin = System.Windows.Forms.Padding.Empty;
			progressBar.TabIndex = 1;
			// 
			// SplashScreenForm
			// 
			layoutPanel.ColumnCount = 1;
			layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
			layoutPanel.RowCount = 2;
			layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
			layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 26F));
			layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
			layoutPanel.Padding = new System.Windows.Forms.Padding(8, 0, 8, 6);
			layoutPanel.Controls.Add(wordmarkLabel, 0, 0);
			layoutPanel.Controls.Add(progressBar, 0, 1);

			BorderStyle = NostalgicPlayer.Controls.Types.BorderStyle.Thin;
			ClientSize = new System.Drawing.Size(338, 170);
			ControlBox = false;
			Controls.Add(layoutPanel);
			MaximizeBox = false;
			MinimizeBox = false;
			Name = "SplashScreenForm";
			ShowIcon = false;
			StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
			layoutPanel.ResumeLayout(false);
			ResumeLayout(false);
		}

		#endregion

		private System.Windows.Forms.TableLayoutPanel layoutPanel;
		private System.Windows.Forms.Label wordmarkLabel;
		private NostalgicPlayer.Controls.Progress.NostalgicProgressBar progressBar;
	}
}
