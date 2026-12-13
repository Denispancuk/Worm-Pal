using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.ComponentModel;
using VibeCode_V2.ViewModels;

namespace VibeCode_V2.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _initialized;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        await _viewModel.InitializeAsync();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
        {
            return;
        }

        var page = e.Key switch
        {
            Key.D1 or Key.NumPad1 => "Tasks",
            Key.D2 or Key.NumPad2 => "Achievements",
            Key.D3 or Key.NumPad3 => "Shop",
            Key.D4 or Key.NumPad4 => "Statistics",
            _ => null
        };
        if (page is not null)
        {
            _viewModel.NavigateCommand.Execute(page);
            e.Handled = true;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.CurrentPageKey))
        {
            return;
        }

        var translate = new TranslateTransform(0, 12);
        PageHost.RenderTransform = translate;
        PageHost.Opacity = 0;
        var duration = TimeSpan.FromMilliseconds(180);
        PageHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, duration));
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.Dispose();
        base.OnClosed(e);
    }
}
