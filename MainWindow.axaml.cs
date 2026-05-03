using Avalonia.Controls;
using System;

namespace Project;

public partial class MainWindow : Window
{
    private string? selectedMode;

    public MainWindow()
    {
        InitializeComponent();

        var modeSelector = this.Find<ComboBox>("ModeSelector");
        var actionButton = this.Find<Button>("ActionButton");
        var statusText = this.Find<TextBlock>("SelectionStatus");

        if (modeSelector != null)
        {
            modeSelector.SelectionChanged += (sender, e) =>
            {
                if (modeSelector.SelectedItem is ComboBoxItem item)
                {
                    selectedMode = item.Content?.ToString()?.Replace("📤 ", "").Replace("📥 ", "");

                    if (statusText != null)
                    {
                        statusText.Text = $"✅ Выбран режим: {selectedMode}";
                    }

                    if (actionButton != null)
                    {
                        actionButton.IsEnabled = true;
                    }
                }
            };
        }

        if (actionButton != null)
        {
            actionButton.Click += (sender, e) =>
            {
                if (selectedMode == "Передать")
                {
                    var transmitWindow = new TransmitWindow();
                    transmitWindow.Show(this);
                }
                //else if (selectedMode == "Принять")
                //{
                //    var recieveWindow = new ReceiveWindow();
                //    recieveWindow.Show(this);
                //}
            };
        }
    }
}