using System;
using System.Windows;
using System.Windows.Controls;
using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;

namespace HCI_2025_Project_Template.Views;

/// <summary>
/// Tabela dokumenata koji su u obradi i završenih danas.
/// </summary>
public partial class PendingUploadsControl : UserControl
{
    private readonly PendingUploadMonitor _monitor;
    private readonly PendingUploadsViewModel _viewModel;
    private readonly Action<int> _openDocument;

    public PendingUploadsControl(PendingUploadMonitor monitor, Action<int> openDocument)
    {
        InitializeComponent();

        _monitor = monitor;
        _openDocument = openDocument;
        _viewModel = new PendingUploadsViewModel(monitor);
        PendingGrid.ItemsSource = _viewModel.Rows;

        Refresh();

        _monitor.StateChanged += OnStateChanged;
        Unloaded += (_, _) => _monitor.StateChanged -= OnStateChanged;
    }

    // Stanje se mijenja na pozadinskoj niti, pa osvježavanje ide na UI nit.
    private void OnStateChanged()
    {
        Dispatcher.BeginInvoke(new Action(Refresh));
    }

    private void Refresh()
    {
        _viewModel.Refresh();
        EmptyText.Visibility = _viewModel.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: int documentId })
            _openDocument(documentId);
    }
}
