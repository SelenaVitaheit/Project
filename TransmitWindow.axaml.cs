using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using ScottPlot.Avalonia;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;

namespace Project;

public partial class TransmitWindow : Window
{
    private bool _isRunning = false;
    private Sender? _sender;
    private DispatcherTimer _uiUpdateTimer;
    private Stopwatch _speedStopwatch, _elapsedTimeStopwatch;
    private long _lastBytesSent = 0;
    private Diagrams? _diagrams;
    private TextBlock? _speedTxt, _packetsTxt, _bytesTxt, _timeTxt;
    public ObservableCollection<string> Logs { get; } = new();

    public TransmitWindow()
    {
        InitializeComponent();

        this.Find<ItemsControl>("LogList")!.ItemsSource = Logs;
        var chart = this.Find<AvaPlot>("SpeedChart");
        if (chart != null) _diagrams = new Diagrams(chart);

        SetupRangeToggle("PacketsRangeToggle", "PacketsSingleBox", "PacketsFromBox", "PacketsToBox");
        SetupRangeToggle("PauseRangeToggle", "PauseSingleBox", "PauseFromBox", "PauseToBox");
        SetupRangeToggle("SizeRangeToggle", "SizeSingleBox", "SizeFromBox", "SizeToBox");

        _speedTxt = this.Find<TextBlock>("SpeedValue");
        _packetsTxt = this.Find<TextBlock>("PacketsSentValue");
        _bytesTxt = this.Find<TextBlock>("BytesSentValue");
        _timeTxt = this.Find<TextBlock>("ElapsedTimeValue");

        _speedStopwatch = new Stopwatch();
        _elapsedTimeStopwatch = new Stopwatch();
        _uiUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiUpdateTimer.Tick += UpdateStatisticsUi!;

        this.Find<Button>("StartStopButton")!.Click += (s, e) =>
        {
            if (!_isRunning)
            {
                if (!TryCollectParameters(out Parameters parameters))
                {
                    Logs.Add($"[{DateTime.Now:HH:mm:ss}] Ошибка ввода."); return;
                }
                _sender = new Sender(parameters);
                _sender.OnLogMessage += (msg) => Dispatcher.UIThread.Post(() => Logs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}"));

                _sender.Start();
                _diagrams?.Clear();
                _speedStopwatch.Restart();
                _elapsedTimeStopwatch.Restart();
                _uiUpdateTimer.Start();

                _isRunning = true;
                ((Button)s!).Content = "| | СТОП";
                ((Button)s!).Background = Avalonia.Media.Brush.Parse("#E53E3E");
            }
            else
            {
                _sender?.Stop();
                _uiUpdateTimer.Stop();
                _speedStopwatch.Stop();
                _elapsedTimeStopwatch.Stop();
                _isRunning = false;
                ((Button)s!).Content = "▶ СТАРТ";
                ((Button)s!).Background = Avalonia.Media.Brush.Parse("#38A169");
            }
        };
    }

    private void UpdateStatisticsUi(object sender, EventArgs e)
    {
        if (_sender == null) return;
        long currentBytes = Interlocked.Read(ref _sender.TotalBytesSent);
        long currentPackets = Interlocked.Read(ref _sender.TotalPacketsSent);

        if (_bytesTxt != null) _bytesTxt.Text = $"{currentBytes:N0} байт";
        if (_packetsTxt != null) _packetsTxt.Text = $"{currentPackets:N0}";
        if (_timeTxt != null) _timeTxt.Text = _elapsedTimeStopwatch.Elapsed.ToString(@"hh\:mm\:ss");

        double elapsed = _speedStopwatch.Elapsed.TotalSeconds;
        if (elapsed > 0.5)
        {
            double kbps = ((currentBytes - _lastBytesSent) * 8.0) / 1024.0 / elapsed;
            if (_speedTxt != null) _speedTxt.Text = $"{kbps:N2} Кбит/с";

            _lastBytesSent = currentBytes;
            _speedStopwatch.Restart();
            _diagrams?.AddPoint(_elapsedTimeStopwatch.Elapsed.TotalSeconds, kbps);
        }
    }

    private bool TryCollectParameters(out Parameters p)
    {
        p = new Parameters();
        try
        {
            p.IpAddress = $"{this.Find<TextBox>("IpPart1")?.Text}.{this.Find<TextBox>("IpPart2")?.Text}.{this.Find<TextBox>("IpPart3")?.Text}.{this.Find<TextBox>("IpPart4")?.Text}";
            p.Port = int.Parse(this.Find<TextBox>("PortTextBox")?.Text ?? "12345");
            p.Protocol = this.Find<ComboBox>("ProtocolSelector")?.SelectedIndex == 0 ? ProtocolType.TCP : ProtocolType.UDP;

            bool pktRange = this.Find<ToggleButton>("PacketsRangeToggle")?.IsChecked == true;
            p.MinPackets = int.Parse(this.Find<TextBox>(pktRange ? "PacketsFromBox" : "PacketsSingleBox")!.Text);
            p.MaxPackets = pktRange ? int.Parse(this.Find<TextBox>("PacketsToBox")!.Text) : p.MinPackets;

            bool pauseRange = this.Find<ToggleButton>("PauseRangeToggle")?.IsChecked == true;
            p.MinDelay = int.Parse(this.Find<TextBox>(pauseRange ? "PauseFromBox" : "PauseSingleBox")!.Text);
            p.MaxDelay = pauseRange ? int.Parse(this.Find<TextBox>("PauseToBox")!.Text) : p.MinDelay;

            bool sizeRange = this.Find<ToggleButton>("SizeRangeToggle")?.IsChecked == true;
            p.MinPayload = int.Parse(this.Find<TextBox>(sizeRange ? "SizeFromBox" : "SizeSingleBox")!.Text);
            p.MaxPayload = sizeRange ? int.Parse(this.Find<TextBox>("SizeToBox")!.Text) : p.MinPayload;
            return true;
        }
        catch { return false; }
    }

    private void SetupRangeToggle(string t, string s, string f, string to)
    {
        var tog = this.Find<ToggleButton>(t); var sng = this.Find<TextBox>(s);
        var frm = this.Find<TextBox>(f); var tbox = this.Find<TextBox>(to);
        if (tog == null || sng == null || frm == null || tbox == null) return;

        tog.Click += delegate {
            sng.IsVisible = tog.IsChecked != true;
            frm.IsVisible = tbox.IsVisible = tog.IsChecked == true;
        };
    }
}