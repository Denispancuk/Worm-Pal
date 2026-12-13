using System.Windows.Controls;
using System.Windows.Controls;
using VibeCode_V2.ViewModels;

namespace VibeCode_V2.Controls;

public partial class NavigationBar : UserControl
{
    public NavigationBar()
    {
        InitializeComponent();
    }

    private void OnNavigationClick(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && sender is RadioButton { CommandParameter: string page })
        {
            viewModel.NavigateCommand.Execute(page);
        }
    }
}
