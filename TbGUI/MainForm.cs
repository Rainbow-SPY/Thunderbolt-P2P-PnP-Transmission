namespace Chiimiko.Thunderbolt.UI;

public partial class MainForm : Form
{
    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        Formatting = Formatting.None
    };

    private readonly bool _debug;
    private readonly AppPaths _paths;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private TbF? _service;
    private bool _monitorStarted;

    public MainForm(string[] args)
    {
        InitializeComponent();

        _debug = args.Any(argument =>
            argument.Equals("--debug", StringComparison.OrdinalIgnoreCase));

        webView.KeyDown += OnWebViewKeyDown;

        _paths = AppPaths.Create();
        NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        Shown += OnShown;
    }

    private async void OnShown(object? sender, EventArgs e) =>
        await InitializeAsync();

    private async Task InitializeAsync()
    {
        try
        {
            Directory.CreateDirectory(_paths.DataDirectory);
            Directory.CreateDirectory(_paths.WebView2Directory);

            _service = new TbF(new TbFOptions(_paths.DataDirectory));
            _service.IncomingTransferRequested += OnIncomingTransferRequested;
            _service.TransferProgressChanged += OnTransferProgressChanged;
            _service.TransferCompleted += OnTransferCompleted;

            var environment = await CoreWebView2Environment.CreateAsync(
                null,
                _paths.WebView2Directory);

            await webView.EnsureCoreWebView2Async(environment);

            var core = webView.CoreWebView2;

            core.Settings.AreDevToolsEnabled = _debug;
            core.Settings.AreDefaultContextMenusEnabled = _debug;


            core.WebMessageReceived += OnWebMessageReceived;
            core.NavigationCompleted += OnNavigationCompleted;
            core.NavigateToString(MainPage.Html);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                exception.Message,
                "BoltDrop",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void OnWebViewKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (_debug || eventArgs.KeyCode is not Keys.F12)
            return;

        eventArgs.Handled = true;
        eventArgs.SuppressKeyPress = true;
    }

    private async void OnNavigationCompleted(
        object? sender,
        CoreWebView2NavigationCompletedEventArgs eventArgs)
    {
        if (!eventArgs.IsSuccess)
        {
            PostMessage(new { type = "error", message = "界面加载失败。" });
            return;
        }

        if (!_monitorStarted)
        {
            _monitorStarted = true;
            _ = MonitorAsync();
        }

        await RefreshAsync();
    }

    private async Task MonitorAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(8));

        try
        {
            while (await timer.WaitForNextTickAsync(_lifetime.Token))
                await RefreshAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async void OnWebMessageReceived(
        object? sender,
        CoreWebView2WebMessageReceivedEventArgs eventArgs)
    {
        if (_service is null)
            return;

        try
        {
            var root = JObject.Parse(eventArgs.WebMessageAsJson);

            if (root["action"]?.Value<string>() is not { } action)
                return;

            switch (action)
            {
                case "inspect":
                    await RefreshAsync();
                    break;
                case "pair":
                    await _service.TrustPeerAsync(
                        root["machineId"]!.Value<Guid>(),
                        _lifetime.Token);
                    await RefreshAsync();
                    break;
                case "send":
                    await SelectAndSendAsync(root["machineId"]!.Value<Guid>());
                    break;
                case "decision":
                    _service.DecideTransfer(
                        root["transferId"]!.Value<Guid>(),
                        root["accepted"]!.Value<bool>());
                    break;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            PostMessage(new { type = "error", message = exception.Message });
        }
    }

    private async Task RefreshAsync()
    {
        if (_service is null || webView.CoreWebView2 is null ||
            !await _refreshGate.WaitAsync(0))
            return;

        try
        {
            PostMessage(new { type = "busy" });

            var snapshot = await _service.InspectAsync(_lifetime.Token);
            PostMessage(new { type = "snapshot", snapshot });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            PostMessage(new { type = "error", message = exception.Message });
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private void OnNetworkAddressChanged(object? sender, EventArgs eventArgs)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        try
        {
            // ReSharper disable once AsyncVoidMethod
            BeginInvoke(async void () =>
            {
                try
                {
                    await Task.Delay(650, _lifetime.Token);
                    await RefreshAsync();
                }
                catch (OperationCanceledException)
                {
                }
            });
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task SelectAndSendAsync(Guid machineId)
    {
        using var dialog = new OpenFileDialog();
        dialog.Multiselect = true;
        dialog.CheckFileExists = true;
        dialog.Filter = "All files (*.*)|*.*";

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        var result = await _service!.SendFilesAsync(
            machineId,
            dialog.FileNames,
            _lifetime.Token);

        PostMessage(new { type = "transferResult", result });
    }

    private void OnIncomingTransferRequested(
        object? sender,
        IncomingTransferEventArgs eventArgs)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            _service?.DecideTransfer(eventArgs.Offer.TransferId, false);
            return;
        }

        try
        {
            BeginInvoke((Action)(() => PostMessage(new
            {
                type = "incomingOffer",
                offer = eventArgs.Offer
            })));
        }
        catch (InvalidOperationException)
        {
            _service?.DecideTransfer(eventArgs.Offer.TransferId, false);
        }
    }

    private void OnTransferProgressChanged(
        object? sender,
        TransferProgressEventArgs eventArgs)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        try
        {
            BeginInvoke((Action)(() => PostMessage(new
            {
                type = "progress",
                progress = eventArgs
            })));
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void OnTransferCompleted(
        object? sender,
        TransferCompletedEventArgs eventArgs)
    {
        if (eventArgs.IsSending || IsDisposed || !IsHandleCreated)
            return;

        try
        {
            BeginInvoke((Action)(() => PostMessage(new
            {
                type = "transferCompleted",
                completed = eventArgs
            })));
        }
        catch (InvalidOperationException)
        {
        }
    }

    private void PostMessage(object value)
    {
        if (IsDisposed || webView.CoreWebView2 is null)
            return;

        webView.CoreWebView2.PostWebMessageAsJson(
            JsonConvert.SerializeObject(value, JsonSettings));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
        _lifetime.Cancel();

        if (_service is not null)
            _ = _service.DisposeAsync();

        _lifetime.Dispose();
        base.OnFormClosed(e);
    }
}
