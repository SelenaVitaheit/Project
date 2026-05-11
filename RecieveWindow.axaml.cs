using Avalonia.Controls;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading;

namespace Project;

public partial class ReceiveWindow : Window
{
    private bool _isRunning = false;
    private Getter? _getter;

    private DispatcherTimer _uiUpdateTimer;
    private Stopwatch _speedStopwatch;
    private long _lastBytesReceived = 0;

    private TextBlock? _speedTxt, _packetsTxt, _bytesTxt;

    public ObservableCollection<string> Logs { get; } = new();

    public ReceiveWindow()
    {
        InitializeComponent();

        var logList = this.Find<ItemsControl>("LogList");
        if (logList != null) logList.ItemsSource = Logs;

        _speedTxt = this.Find<TextBlock>("SpeedValue");
        _packetsTxt = this.Find<TextBlock>("PacketsReceivedValue");
        _bytesTxt = this.Find<TextBlock>("DataReceivedValue");

        // Подгружаем IP-адреса в ComboBox
        LoadNetworkInterfaces();

        _speedStopwatch = new Stopwatch();
        _uiUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiUpdateTimer.Tick += UpdateStatisticsUi!;

        var startStopButton = this.Find<Button>("StartStopButton");
        if (startStopButton != null)
        {
            startStopButton.Click += OnStartStopClick!;
        }
    }

    private void LoadNetworkInterfaces()
    {
        var combo = this.Find<ComboBox>("ProcessComboBox");
        if (combo == null) return;

        var ipList = new List<string>
        {
            "Любой (0.0.0.0)",
            "Локальный (127.0.0.1)"
        };

        try
        {
            // Получаем реальные IP вашего ПК в сети
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !ip.ToString().StartsWith("127."))
                {
                    ipList.Add($"Сеть ({ip})");
                }
            }
        }
        catch { }

        combo.ItemsSource = ipList;
        combo.SelectedIndex = 0; // По умолчанию выбран "Любой (0.0.0.0)"
    }

    private void OnStartStopClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var startStopButton = (Button)sender;

        if (!_isRunning)
        {
            if (!int.TryParse(this.Find<TextBox>("PortTextBox")?.Text, out int port))
            {
                Logs.Add($"[{DateTime.Now:HH:mm:ss}] Ошибка: Введите корректный порт.");
                return;
            }

            // Читаем выбранный IP из ComboBox
            string selectedComboItem = (this.Find<ComboBox>("ProcessComboBox")?.SelectedItem as string) ?? "0.0.0.0";
            string ipToBind = "0.0.0.0";

            // Вытаскиваем IP из скобок, например из "Любой (0.0.0.0)" достаем "0.0.0.0"
            if (selectedComboItem.Contains("(") && selectedComboItem.Contains(")"))
            {
                int start = selectedComboItem.IndexOf('(') + 1;
                int end = selectedComboItem.IndexOf(')');
                ipToBind = selectedComboItem.Substring(start, end - start);
            }

            // Читаем протокол
            var protocolCombo = this.Find<ComboBox>("ProtocolSelector");
            var protocol = (protocolCombo?.SelectedIndex == 0) ? ProtocolType.TCP : ProtocolType.UDP;

            var parameters = new Parameters
            {
                IpAddress = ipToBind,
                Port = port,
                Protocol = protocol
            };

            _getter = new Getter(parameters);
            _getter.OnLogMessage += (msg) =>
                Dispatcher.UIThread.Post(() => Logs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}"));

            _getter.Start();

            _speedStopwatch.Restart();
            _uiUpdateTimer.Start();

            _isRunning = true;
            startStopButton.Content = "| | СТОП";
            startStopButton.Background = Avalonia.Media.Brush.Parse("#E53E3E");
            ToggleInputs(false);
        }
        else
        {
            _getter?.Stop();
            _uiUpdateTimer.Stop();
            _speedStopwatch.Stop();

            _isRunning = false;
            startStopButton.Content = "▶ СТАРТ";
            startStopButton.Background = Avalonia.Media.Brush.Parse("#38A169");
            ToggleInputs(true);
        }
    }

    private void UpdateStatisticsUi(object sender, EventArgs e)
    {
        if (_getter == null) return;

        long currentBytes = Interlocked.Read(ref _getter.TotalBytesReceived);
        long currentPackets = Interlocked.Read(ref _getter.TotalPacketsReceived);

        if (_bytesTxt != null) _bytesTxt.Text = $"{currentBytes:N0} байт";
        if (_packetsTxt != null) _packetsTxt.Text = $"{currentPackets:N0}";

        double elapsedSeconds = _speedStopwatch.Elapsed.TotalSeconds;
        if (elapsedSeconds > 0.5)
        {
            long bytesDelta = currentBytes - _lastBytesReceived;
            double kbps = (bytesDelta * 8.0) / 1024.0 / elapsedSeconds;

            if (_speedTxt != null) _speedTxt.Text = $"{kbps:N2} Кбит/с";

            _lastBytesReceived = currentBytes;
            _speedStopwatch.Restart();
        }
    }

    private void ToggleInputs(bool isEnabled)
    {
        var portBox = this.Find<TextBox>("PortTextBox");
        var processBox = this.Find<ComboBox>("ProcessComboBox");
        var protocolBox = this.Find<ComboBox>("ProtocolSelector");

        if (portBox != null) portBox.IsEnabled = isEnabled;
        if (processBox != null) processBox.IsEnabled = isEnabled;
        if (protocolBox != null) protocolBox.IsEnabled = isEnabled;
    }
}