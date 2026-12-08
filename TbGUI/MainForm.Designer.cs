namespace Chiimiko.Thunderbolt.UI;

partial class MainForm
{
    private IContainer? components;
    private WebView2 webView = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            components?.Dispose();

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        webView = new WebView2();
        ((ISupportInitialize)webView).BeginInit();
        SuspendLayout();

        webView.AllowExternalDrop = false;
        webView.CreationProperties = null;
        webView.DefaultBackgroundColor = Color.FromArgb(16, 20, 29);
        webView.Dock = DockStyle.Fill;
        webView.Location = new Point(0, 0);
        webView.Name = "webView";
        webView.Size = new Size(1120, 760);
        webView.TabIndex = 0;
        webView.ZoomFactor = 1D;

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1120, 760);
        Controls.Add(webView);
        MinimumSize = new Size(760, 560);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "BoltDrop";

        ((ISupportInitialize)webView).EndInit();
        ResumeLayout(false);
    }
}
