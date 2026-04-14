using Microsoft.Xaml.Behaviors;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace HCI_2025_Project_Template.Behaviors;

public class ComboBoxSearchBehavior : Behavior<ComboBox>
{
    public static readonly DependencyProperty SearchPropertyPathProperty =
        DependencyProperty.Register(nameof(SearchPropertyPath), typeof(string),
            typeof(ComboBoxSearchBehavior),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string),
            typeof(ComboBoxSearchBehavior),
            new PropertyMetadata("Filter..."));

    public string SearchPropertyPath
    {
        get => (string)GetValue(SearchPropertyPathProperty);
        set => SetValue(SearchPropertyPathProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.Loaded += OnLoaded;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.Loaded -= OnLoaded;
        base.OnDetaching();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var comboBox = sender as ComboBox;
        if (comboBox == null) return;

        // Pronađi Popup
        var popup = FindChild<Popup>(comboBox, "PART_Popup");
        if (popup != null)
        {
            popup.Opened += (s, args) => AddSearchBox(popup);
        }
    }

    private void AddSearchBox(Popup popup)
    {
        if (popup.Child is Border border && border.Child is Grid existingGrid)
        {
            // Provjeri da li već postoji search box
            if (existingGrid.RowDefinitions.Count > 1) return;

            // Kreiraj novi Grid sa search box-om
            var newGrid = new Grid();
            newGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            newGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Search TextBox
            var searchBox = new TextBox
            {
                Margin = new Thickness(8),
                Padding = new Thickness(8, 6, 8, 6),
                Style = Application.Current.FindResource("MaterialDesignOutlinedTextBox") as Style
            };

            HintAssist.SetHint(searchBox, Placeholder);
            TextFieldAssist.SetHasClearButton(searchBox, true);

            // Binding direktno prema property-u u ViewModelu
            if (!string.IsNullOrEmpty(SearchPropertyPath))
            {
                var binding = new Binding(SearchPropertyPath)
                {
                    Source = AssociatedObject.DataContext,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                };
                searchBox.SetBinding(TextBox.TextProperty, binding);
            }

            // Foreground binding - koristi DynamicResource
            searchBox.SetResourceReference(TextBox.ForegroundProperty, "MaterialDesignBody");

            // Separator
            var separator = new Border
            {
                Height = 1,
                Margin = new Thickness(0, 4, 0, 0)
            };
            separator.SetResourceReference(Border.BackgroundProperty, "MaterialDesignDivider");

            // Stack panel za search i separator
            var searchPanel = new StackPanel();
            searchPanel.Children.Add(searchBox);
            searchPanel.Children.Add(separator);

            Grid.SetRow(searchPanel, 0);

            // Trenutni sadržaj ide u red 1
            var currentContent = border.Child;
            border.Child = null;
            Grid.SetRow(currentContent, 1);

            // Dodaj sve u novi Grid
            newGrid.Children.Add(searchPanel);
            newGrid.Children.Add(currentContent);

            // Zamijeni sadržaj
            border.Child = newGrid;
        }
    }

    private static T FindChild<T>(DependencyObject parent, string childName) where T : DependencyObject
    {
        if (parent == null) return null;

        T foundChild = null;
        int childrenCount = VisualTreeHelper.GetChildrenCount(parent);

        for (int i = 0; i < childrenCount; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is T typedChild && (string.IsNullOrEmpty(childName) ||
                (child is FrameworkElement fe && fe.Name == childName)))
            {
                foundChild = typedChild;
                break;
            }

            foundChild = FindChild<T>(child, childName);
            if (foundChild != null) break;
        }

        return foundChild;
    }
}
