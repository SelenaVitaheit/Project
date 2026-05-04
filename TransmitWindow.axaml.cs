using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Project;

public partial class TransmitWindow : Window
{
    private bool _isRunning = false;
    public TransmitWindow()
    {
        InitializeComponent();

        // Настройка переключения для количества пакетов
        SetupRangeToggle("PacketsRangeToggle", "PacketsSingleBox", "PacketsFromBox", "PacketsToBox");

        // Настройка переключения для паузы
        SetupRangeToggle("PauseRangeToggle", "PauseSingleBox", "PauseFromBox", "PauseToBox");

        // Настройка переключения для размера
        SetupRangeToggle("SizeRangeToggle", "SizeSingleBox", "SizeFromBox", "SizeToBox");

        var StartStopButton = this.Find<Button>("StartStopButton");
        if (StartStopButton != null)
        { 
            StartStopButton.Click += (s, e) =>
            {
                if (!_isRunning)
                {
                    _isRunning = true;
                    StartStopButton.Content = "| | СТОП";
                    StartStopButton.Background = Avalonia.Media.Brush.Parse("#E53E3E");
                }
                else
                {
                    // СТОП
                    _isRunning = false;
                    StartStopButton.Content = "▶ СТАРТ";
                    StartStopButton.Background = Avalonia.Media.Brush.Parse("#38A169");
                }
            };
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

        // Устанавливаем начальное состояние (константа)
        singleBox.IsVisible = true;
        fromBox.IsVisible = false;
        toBox.IsVisible = false;

        // Подписываемся на клик
        toggle.Click += (s, e) =>
        {
            bool isRange = toggle.IsChecked == true;

            singleBox.IsVisible = !isRange;
            fromBox.IsVisible = isRange;
            toBox.IsVisible = isRange;
        };
    }

}