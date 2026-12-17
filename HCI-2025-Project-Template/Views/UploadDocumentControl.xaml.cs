using HCI_2025_Project_Template.Services;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using HCI_2025_Project_Template.ViewModels;

namespace HCI_2025_Project_Template.Views;

public partial class UploadDocumentControl : UserControl
{
    public UploadDocumentControl()
    {
        InitializeComponent();
    }

    private UploadDocumentViewModel ViewModel => (UploadDocumentViewModel)DataContext;

    private void ChooseFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = LocalizationService.Get("Str_Upload_FileFilter")
        };

        if (dialog.ShowDialog() == true)
            ViewModel.SetFile(dialog.FileName);
    }

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            ViewModel.SetFile(files[0]);
    }
}
