using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SoundHop.Audio;
using SoundHop.Streaming;
using Forms = System.Windows.Forms;

namespace SoundHop;

public partial class MainWindow : Window
{
    readonly DispatcherTimer pulse = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly Brush mint = new SolidColorBrush(Color.FromRgb(122, 242, 198));
    readonly Brush grey = new SolidColorBrush(Color.FromRgb(166, 182, 201));
    readonly Brush dark = new SolidColorBrush(Color.FromRgb(50, 66, 83));
    readonly Brush peach = new SolidColorBrush(Color.FromRgb(255, 173, 151));
    Forms.NotifyIcon? tray;
    System.Drawing.Icon? icon;
    Session? session;
    bool busy, closing, canClose;
    int level;
    long lastSignal, copiedUntil;
    internal string? CurrentLink => session?.Link;

    public MainWindow()
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 14);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 12);
        for (int i = 0; i < 32; i++)
            Meter.Children.Add(new Border { Margin = new Thickness(0,0,3,0), CornerRadius = new CornerRadius(2), Background = dark });
        pulse.Tick += Tick;
        Loaded += OnLoaded;
        Closing += OnClosing;
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized && tray != null) Hide(); };
        Closed += (_, _) =>
        {
            pulse.Stop();
            if (tray != null)
            {
                tray.Visible = false;
                tray.ContextMenuStrip?.Dispose();
                tray.Dispose();
            }
            icon?.Dispose();
        };
        LoadOptions();
    }

    void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (tray != null) return;
        icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application;
        tray = new Forms.NotifyIcon { Text = "SoundHop", Icon = icon, Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Restore(); };
        tray.ContextMenuStrip.Items.Add("Mở SoundHop", null, (_, _) => Restore());
        tray.ContextMenuStrip.Items.Add("Dừng phát", null, async (_, _) => { if (!busy && session != null) await StopAsync(); });
        tray.ContextMenuStrip.Items.Add("Thoát", null, (_, _) => Close());
    }

    void Restore()
    {
        Show(); WindowState = WindowState.Normal; Activate();
    }

    internal void LoadOptions()
    {
        var oldSource = Sources.SelectedItem as Output;
        var oldNetwork = Networks.SelectedItem as Lan;
        SetIdle();
        try
        {
            var outputs = Output.List();
            Sources.ItemsSource = outputs;
            Sources.SelectedItem = outputs.FirstOrDefault(o => o.Id == oldSource?.Id) ?? outputs[0];
            Sources.ToolTip = "Chọn đúng thiết bị mà ứng dụng trên PC đang phát.";
        }
        catch (Exception)
        {
            Sources.ItemsSource = new[] {new Output(Output.ToneId, "Âm thử • Trái rồi phải")};
            Sources.SelectedIndex = 0;
            Notice("Không tìm thấy loa. Kiểm tra thiết bị đầu ra và dịch vụ Windows Audio.");
        }
        try
        {
            var nets = Lan.Available();
            Networks.ItemsSource = nets;
            Networks.SelectedItem = nets.FirstOrDefault(n => n.Address.Equals(oldNetwork?.Address)) ?? nets.FirstOrDefault();
            if (nets.Count == 0) Notice("Chưa có IPv4 nội bộ. Kết nối PC vào mạng nhà rồi bấm làm mới.");
        }
        catch (Exception) { Notice("Chưa đọc được danh sách mạng. Bấm làm mới để thử lại."); }
        Controls();
    }

    void Controls()
    {
        Toggle.IsEnabled = !busy && (session != null || (Networks.SelectedItem != null && Sources.SelectedItem != null));
        Copy.IsEnabled = session != null && !busy;
        Sources.IsEnabled = Networks.IsEnabled = Refresh.IsEnabled = !busy && session == null;
    }

    void SetIdle()
    {
        pulse.Stop();
        level = 0;
        DrawMeter();
        Indicator.Fill = grey;
        Status.Text = "Chưa phát";
        Hint.Foreground = grey;
        Hint.Text = "Dùng chung mạng với iPhone. PC có thể cắm dây mạng vào cùng bộ phát Wi-Fi.";
        PairHint.Text = "Kết nối tai nghe với iPhone, sau đó bấm Bắt đầu phát để tạo mã QR.";
        PlayText.Text = "Bắt đầu phát";
        PlayIcon.Text = "\uE768";
        Toggle.Background = mint;
        Placeholder.Visibility = Visibility.Visible;
        Qr.Source = null;
        Copy.Content = "Sao chép liên kết";
        if (tray != null) tray.Text = "SoundHop";
    }

    void Notice(string text)
    {
        Hint.Text = text; Hint.Foreground = peach;
    }

    async void ToggleClick(object sender, RoutedEventArgs args)
    {
        if (busy) return;
        if (session != null) { await StopAsync(); return; }
        if (Sources.SelectedItem is Output output && Networks.SelectedItem is Lan net)
            await BeginAsync(net.Address, output.Id);
    }

    internal async Task BeginAsync(IPAddress address, string source)
    {
        busy = true;
        Controls();
        PlayText.Text = "Đang mở…";
        try
        {
            session = new Session(address, source);
            await session.StartAsync();
            var size = PairingCode.Size;
            var qr = BitmapSource.Create(size, size, 96, 96, PixelFormats.Gray8, null, PairingCode.Pixels(session.Link), size);
            qr.Freeze();
            Qr.Source = qr;
            Placeholder.Visibility = Visibility.Collapsed;
            Toggle.Background = peach;
            PlayIcon.Text = "\uE71A";
            PlayText.Text = "Dừng phát";
            if (tray != null) tray.Text = "SoundHop • Đang chia sẻ âm thanh";
            Hint.Foreground = grey;
            lastSignal = copiedUntil = 0;
            Tick(null, EventArgs.Empty);
            pulse.Start();
        }
        catch (Exception e)
        {
            await Release();
            Notice(e is System.Runtime.InteropServices.COMException
                ? $"Không mở được đầu ra (0x{e.HResult:X8}). Thử chọn loa khác hoặc Âm thử rồi phát lại."
                : "Không mở được phiên. Kiểm tra mạng và nguồn âm. " + e.GetBaseException().Message);
        }
        finally { Finish(); }
    }

    void Finish()
    {
        busy = false;
        Controls();
        if (closing) Dispatcher.BeginInvoke(new Action(Close));
    }

    async Task Release()
    {
        var current = session;
        session = null;
        SetIdle();
        if (current != null)
        {
            try { await current.DisposeAsync(); }
            catch (Exception) { Notice("Thiết bị phản hồi chậm. Hãy đóng và mở lại SoundHop."); }
        }
    }

    internal async Task StopAsync()
    {
        if (busy) return;
        busy = true;
        Controls();
        try { await Release(); }
        finally { Finish(); }
    }

    async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (canClose || (!busy && session == null)) return;
        e.Cancel = true;
        closing = true;
        if (busy) return;
        await StopAsync();
        canClose = true;
    }

    async void Tick(object? sender, EventArgs e)
    {
        if (session == null) return;
        if (!busy && session.Failure != null)
        {
            await StopAsync();
            Notice("Nguồn âm đã ngắt. Bấm làm mới rồi chọn lại thiết bị.");
            return;
        }
        int peak = session.ReadPeak();
        level = Math.Max(level - 3, (int)Math.Round(32 * Math.Sqrt(peak / 32768.0)));
        DrawMeter();
        if (peak > 6) lastSignal = Environment.TickCount64;
        string? listener = session.Listener;
        Status.Text = listener == null ? "Chờ iPhone" : "Đã kết nối";
        Indicator.Fill = mint;
        PairHint.Text = listener == null ? "Mở Camera trên iPhone, quét mã rồi chọn Bắt đầu nghe trong Safari." :
            $"Đang truyền tới {listener}.\nKhông chia sẻ mã QR này.";
        Hint.Text = lastSignal != 0 && Environment.TickCount64 - lastSignal < 1800
            ? "Đang có tín hiệu. Chỉ chia sẻ mã QR với thiết bị của bạn."
            : "Chưa có tín hiệu. Hãy phát nhạc trên PC và kiểm tra đầu ra đã chọn.";
        if (Environment.TickCount64 > copiedUntil) Copy.Content = "Sao chép liên kết";
    }

    void DrawMeter()
    {
        for (int i = 0; i < Meter.Children.Count; i++)
            ((Border)Meter.Children[i]).Background = i < level ? mint : dark;
    }

    void RefreshClick(object sender, RoutedEventArgs e) => LoadOptions();

    void CopyClick(object sender, RoutedEventArgs e)
    {
        if (session == null) return;
        try { Clipboard.SetText(session.Link); Copy.Content = "Đã sao chép"; }
        catch { Copy.Content = "Thử sao chép lại"; }
        copiedUntil = Environment.TickCount64 + 2000;
    }

    void HelpClick(object sender, RoutedEventArgs e)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "HUONG-DAN.html");
        if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        else MessageBox.Show(this, "1. Kết nối tai nghe với iPhone. Dùng chung mạng nhà với PC.\n2. Chọn đầu ra đang phát nhạc và mạng của PC. Bấm Bắt đầu phát.\n3. Nếu Windows hỏi, chỉ cho phép trên mạng riêng.\n4. Dùng Camera iPhone quét mã, mở Safari và bấm Bắt đầu nghe.\n5. Để thử đường truyền, chọn Âm thử thay cho đầu ra Windows.\n\nChỉ dùng trên mạng riêng. Âm thanh truyền qua mạng không mã hóa.", "Hướng dẫn SoundHop");
    }
}
