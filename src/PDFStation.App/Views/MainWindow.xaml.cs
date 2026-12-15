using System.ComponentModel;
using System.Windows;
using PDFStation.ViewModels;

namespace PDFStation.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        Closing += OnClosing;
    }

    private void OnClosing(object? sender, CancelEventArgs e) => _vm.SaveSettings();

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void DropZone_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files) _vm.AddPendingFiles(files);
        e.Handled = true;
    }
}
