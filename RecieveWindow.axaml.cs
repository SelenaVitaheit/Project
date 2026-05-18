using Avalonia.Controls;
using Avalonia.Threading;
using ScottPlot.Avalonia;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;

namespace Project;

public partial class ReceiveWindow : Window
{
    private bool _isRunning = false;
    private Getter? _getter;
    private DispatcherTimer _uiUpdateTimer;
    private Stopwatch _speedStopwatch, _elapsedTimeStopwatch;
    private long _lastBytesReceived = 0;
    private TextBlock? _speedTxt, _packetsTxt, _bytesTxt;
    private Diagrams? _diagrams;
    public ObservableCollection<string> Logs { get; } = new();

    public ReceiveWindow()
    {
        InitializeComponent();

        this.Find<ItemsControl>("LogList")!.ItemsSource = Logs;
        var chart = this.Find<AvaPlot>("SpeedChart");
        if (chart != null) _diagrams = new Diagrams(chart);

        _speedTxt = this.Find<TextBlock>("SpeedValue");
        _packetsTxt = this.Find<TextBlock>("PacketsReceivedValue");
        _bytesTxt = this.Find<TextBlock>("DataReceivedValue");

        LoadNetworkInterfaces();

        _speedStopwatch = new Stopwatch();
        _elapsedTimeStopwatch = new Stopwatch();
        _uiUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiUpdateTimer.Tick += UpdateStatisticsUi!;

        this.Find<Button>("StartStopButton")!.Click += (s, e) =>
        {
            if (!_isRunning)
            {
                if (!int.TryParse(this.Find<TextBox>("PortTextBox")?.Text, out int port))
                {
                    Logs.Add($"[{DateTime.Now:HH:mm:ss}] Ошибка: Введите корректный порт."); return;
                }

                string comboText = (this.Find<ComboBox>("ProcessComboBox")?.SelectedItem as string) ?? "0.0.0.0";
                string ipBind = "0.0.0.0";
                if (comboText.Contains("(") && comboText.Contains(")"))
                    ipBind = comboText.Substring(comboText.IndexOf('(') + 1, comboText.IndexOf(')') - comboText.IndexOf('(') - 1);

                var p = new Parameters
                {
                    IpAddress = ipBind,
                    Port = port,
                    Protocol = this.Find<ComboBox>("ProtocolSelector")?.SelectedIndex == 0 ? ProtocolType.TCP : ProtocolType.UDP
                };

                _getter = new Getter(p);
                _getter.OnLogMessage += (msg) => Dispatcher.UIThread.Post(() => Logs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}"));

                _getter.Start();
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
                _getter?.Stop();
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
        if (_getter == null) return;
        long currentBytes = Interlocked.Read(ref _getter.TotalBytesReceived);
        long currentPackets = Interlocked.Read(ref _getter.TotalPacketsReceived);

        if (_bytesTxt != null) _bytesTxt.Text = $"{currentBytes:N0} байт";
        if (_packetsTxt != null) _packetsTxt.Text = $"{currentPackets:N0}";

        double elapsed = _speedStopwatch.Elapsed.TotalSeconds;
        if (elapsed > 0.5)
        {
            double kbps = ((currentBytes - _lastBytesReceived) * 8.0) / 1024.0 / elapsed;
            if (_speedTxt != null) _speedTxt.Text = $"{kbps:N2} Кбит/с";

            _lastBytesReceived = currentBytes;
            _speedStopwatch.Restart();
            _diagrams?.AddPoint(_elapsedTimeStopwatch.Elapsed.TotalSeconds, kbps);
        }
    }

    private void LoadNetworkInterfaces()
    {
        var combo = this.Find<ComboBox>("ProcessComboBox");
        if (combo == null) return;
        var ipList = new List<string> { "Любой (0.0.0.0)", "Локальный (127.0.0.1)" };
        try
        {
            foreach (var ip in System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName()).AddressList)
                if (ip.AddressFamily == AddressFamily.InterNetwork && !ip.ToString().StartsWith("127."))
                    ipList.Add($"Сеть ({ip})");
        }
        catch { }
        combo.ItemsSource = ipList;
        combo.SelectedIndex = 0;
    }
}