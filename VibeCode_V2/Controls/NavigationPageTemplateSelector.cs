using System.Windows;
using System.Windows.Controls;

namespace VibeCode_V2.Controls;

public sealed class NavigationPageTemplateSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is not string page)
        {
            return null;
        }

        var resourceKey = page switch
        {
            "Tasks" => "TasksPageTemplate",
            "Achievements" => "AchievementsPageTemplate",
            "Shop" => "ShopPageTemplate",
            "Statistics" => "StatisticsPageTemplate",
            _ => "TasksPageTemplate"
        };
        return (container as FrameworkElement)?.FindResource(resourceKey) as DataTemplate;
    }
}
