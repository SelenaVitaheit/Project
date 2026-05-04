using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Project;

public partial class ReceiveWindow : Window
{
    private bool _isRunning = false;

    public ReceiveWindow()
    {
        InitializeComponent();

        var startStopButton = this.Find<Button>("StartStopButton");

        if (startStopButton != null)
        {
            startStopButton.Click += (s, e) =>
            {
                if (!_isRunning)
                {
                    // СТАРТ
                    _isRunning = true;
                    startStopButton.Content = "| | СТОП";
                    startStopButton.Background = Avalonia.Media.Brush.Parse("#E53E3E");
                }
                else
                {
                    // СТОП
                    _isRunning = false;
                    startStopButton.Content = "▶ СТАРТ";
                    startStopButton.Background = Avalonia.Media.Brush.Parse("#38A169");
                }
            };
        }
    }
}