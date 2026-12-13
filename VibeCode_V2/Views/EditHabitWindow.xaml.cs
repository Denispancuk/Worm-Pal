using System.Windows;
using VibeCode_V2.Models;

namespace VibeCode_V2.Views;

public partial class EditHabitWindow : Window
{
    public EditHabitWindow(GameTask task, IReadOnlyList<string> categories)
    {
        InitializeComponent();
        TitleInput.Text = task.Title;
        CategoryInput.ItemsSource = categories;
        CategoryInput.SelectedItem = categories.Contains(task.Category) ? task.Category : categories[0];
        TitleInput.Focus();
        TitleInput.SelectAll();
    }

    public string HabitTitle => TitleInput.Text.Trim();
    public string HabitCategory => CategoryInput.SelectedItem as string ?? "Особисте";

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(HabitTitle))
        {
            DialogResult = true;
        }
    }
}
