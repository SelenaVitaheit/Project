using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading;

namespace Project;

public partial class TransmitWindow : Window
{
    private bool _isRunning = false;
    private Sender? _sender;

    // Таймеры и счетчики
    private DispatcherTimer _uiUpdateTimer;
    private Stopwatch _speedStopwatch;
    private Stopwatch _elapsedTimeStopwatch;
    private long _lastBytesSent = 0;

    // Кеширование элементов UI (чтобы не искать их каждую миллисекунду)
    private TextBlock? _speedTxt, _packetsTxt, _bytesTxt, _timeTxt;

    // Логи
    public ObservableCollection<string> Logs { get; } = new();

    public TransmitWindow()
    {
        InitializeComponent();

        // Привязываем логи
        var logList = this.Find<ItemsControl>("LogList");
        if (logList != null) logList.ItemsSource = Logs;

        // Настройка переключения для диапазонов
        SetupRangeToggle("PacketsRangeToggle", "PacketsSingleBox", "PacketsFromBox", "PacketsToBox");
        SetupRangeToggle("PauseRangeToggle", "PauseSingleBox", "PauseFromBox", "PauseToBox");
        SetupRangeToggle("SizeRangeToggle", "SizeSingleBox", "SizeFromBox", "SizeToBox");

        // Ищем текстовые блоки статистики один раз при старте
        _speedTxt = this.Find<TextBlock>("SpeedValue");
        _packetsTxt = this.Find<TextBlock>("PacketsSentValue");
        _bytesTxt = this.Find<TextBlock>("BytesSentValue");
        _timeTxt = this.Find<TextBlock>("ElapsedTimeValue");

        // Настройка таймеров
        _speedStopwatch = new Stopwatch();
        _elapsedTimeStopwatch = new Stopwatch();
        _uiUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiUpdateTimer.Tick += UpdateStatisticsUi!;

        var StartStopButton = this.Find<Button>("StartStopButton");
        if (StartStopButton != null)
        {
            StartStopButton.Click += (s, e) =>
            {
                if (!_isRunning)
                {
                    // 1. Собираем параметры. Если не вышло - выдаем ошибку и не стартуем
                    if (!TryCollectParameters(out Parameters parameters))
                    {
                        Logs.Add($"[{DateTime.Now:HH:mm:ss}] Ошибка: Проверьте введенные числа.");
                        return;
                    }

                    // 2. Создаем сендер и подписываемся на его логи
                    _sender = new Sender(parameters);
                    _sender.OnLogMessage += (msg) =>
                        Dispatcher.UIThread.Post(() => Logs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}"));

                    // 3. Запускаем отправку!
                    _sender.Start();

                    // 4. Запускаем таймеры для UI
                    _speedStopwatch.Restart();
                    _elapsedTimeStopwatch.Restart();
                    _uiUpdateTimer.Start();

                    _isRunning = true;
                    StartStopButton.Content = "| | СТОП";
                    StartStopButton.Background = Avalonia.Media.Brush.Parse("#E53E3E");
                }
                else
                {
                    // Остановка всего
                    _sender?.Stop();
                    _uiUpdateTimer.Stop();
                    _speedStopwatch.Stop();
                    _elapsedTimeStopwatch.Stop();

                    _isRunning = false;
                    StartStopButton.Content = "▶ СТАРТ";
                    StartStopButton.Background = Avalonia.Media.Brush.Parse("#38A169");
                }
            };
        }
    }

    private void UpdateStatisticsUi(object sender, EventArgs e)
    {
        if (_sender == null) return;

        // Потокобезопасное чтение счетчиков
        long currentBytes = Interlocked.Read(ref _sender.TotalBytesSent);
        long currentPackets = Interlocked.Read(ref _sender.TotalPacketsSent);

        // Обновление UI
        if (_bytesTxt != null) _bytesTxt.Text = $"{currentBytes:N0} байт";
        if (_packetsTxt != null) _packetsTxt.Text = $"{currentPackets:N0}";
        if (_timeTxt != null) _timeTxt.Text = _elapsedTimeStopwatch.Elapsed.ToString(@"hh\:mm\:ss");

        double elapsedSeconds = _speedStopwatch.Elapsed.TotalSeconds;
        if (elapsedSeconds > 0.5)
        {
            long bytesDelta = currentBytes - _lastBytesSent;
            double kbps = (bytesDelta * 8.0) / 1024.0 / elapsedSeconds;

            if (_speedTxt != null) _speedTxt.Text = $"{kbps:N2} Кбит/с";

            _lastBytesSent = currentBytes;
            _speedStopwatch.Restart();
        }
    }

    private bool TryCollectParameters(out Parameters parameters)
    {
        parameters = new Parameters();
        try
        {
            // Собираем IP
            string ip1 = this.Find<TextBox>("IpPart1")?.Text ?? "127";
            string ip2 = this.Find<TextBox>("IpPart2")?.Text ?? "0";
            string ip3 = this.Find<TextBox>("IpPart3")?.Text ?? "0";
            string ip4 = this.Find<TextBox>("IpPart4")?.Text ?? "1";
            parameters.IpAddress = $"{ip1}.{ip2}.{ip3}.{ip4}";

            // Собираем Порт
            string portText = this.Find<TextBox>("PortTextBox")?.Text ?? "12345";
            parameters.Port = int.Parse(portText);

            // Собираем Протокол
            var protocolCombo = this.Find<ComboBox>("ProtocolSelector");
            parameters.Protocol = (protocolCombo?.SelectedIndex == 0) ? ProtocolType.TCP : ProtocolType.UDP;

            // Собираем Пакеты
            var packetsToggle = this.Find<ToggleButton>("PacketsRangeToggle");
            if (packetsToggle?.IsChecked == true)
            {
                parameters.MinPackets = int.Parse(this.Find<TextBox>("PacketsFromBox")!.Text);
                parameters.MaxPackets = int.Parse(this.Find<TextBox>("PacketsToBox")!.Text);
            }
            else
            {
                parameters.MinPackets = int.Parse(this.Find<TextBox>("PacketsSingleBox")!.Text);
                parameters.MaxPackets = parameters.MinPackets;
            }

            // Собираем Паузу
            var pauseToggle = this.Find<ToggleButton>("PauseRangeToggle");
            if (pauseToggle?.IsChecked == true)
            {
                parameters.MinDelay = int.Parse(this.Find<TextBox>("PauseFromBox")!.Text);
                parameters.MaxDelay = int.Parse(this.Find<TextBox>("PauseToBox")!.Text);
            }
            else
            {
                parameters.MinDelay = int.Parse(this.Find<TextBox>("PauseSingleBox")!.Text);
                parameters.MaxDelay = parameters.MinDelay;
            }

            // Собираем Размер
            var sizeToggle = this.Find<ToggleButton>("SizeRangeToggle");
            if (sizeToggle?.IsChecked == true)
            {
                parameters.MinPayload = int.Parse(this.Find<TextBox>("SizeFromBox")!.Text);
                parameters.MaxPayload = int.Parse(this.Find<TextBox>("SizeToBox")!.Text);
            }
            else
            {
                parameters.MinPayload = int.Parse(this.Find<TextBox>("SizeSingleBox")!.Text);
                parameters.MaxPayload = parameters.MinPayload;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private void SetupRangeToggle(string toggleName, string singleName, string fromName, string toName)
    {
        var toggle = this.Find<ToggleButton>(toggleName);
        var singleBox = this.Find<TextBox>(singleName);
        var fromBox = this.Find<TextBox>(fromName);
        var toBox = this.Find<TextBox>(toName);

        if (toggle == null || singleBox == null || fromBox == null || toBox == null)
            return;

        singleBox.IsVisible = true;
        fromBox.IsVisible = false;
        toBox.IsVisible = false;

        toggle.Click += (s, e) =>
        {
            bool isRange = toggle.IsChecked == true;
            singleBox.IsVisible = !isRange;
            fromBox.IsVisible = isRange;
            toBox.IsVisible = isRange;
        };
    }
}