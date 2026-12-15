using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PDFStation.Core.Catalog;
using PDFStation.ViewModels;

namespace PDFStation.Views;

/// <summary>Gestiona los diálogos de archivos y la entrada por arrastrar y soltar de la estación de trabajo.</summary>
public partial class WorkspaceView : UserControl
{
    public WorkspaceView()
    {
        InitializeComponent();
    }

    private WorkspaceViewModel? Vm => DataContext as WorkspaceViewModel;

    private void Back_Click(object sender, RoutedEventArgs e) => Vm?.RequestClose();

    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        var dlg = new OpenFileDialog
        {
            Multiselect = true,
            Title = "Agregar archivos",
            Filter = BuildFilter(vm.Tool)
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) vm.AddInputs(dlg.FileNames);
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        vm.RemoveInputs(InputsList.SelectedItems.Cast<string>().ToList());
    }

    private void Up_Click(object sender, RoutedEventArgs e) => MoveSelected(-1);

    private void Down_Click(object sender, RoutedEventArgs e) => MoveSelected(1);

    private void MoveSelected(int delta)
    {
        if (Vm is not { } vm || InputsList.SelectedIndex < 0) return;
        var index = InputsList.SelectedIndex;
        vm.MoveInput(index, delta);
        var target = index + delta;
        if (target >= 0 && target < InputsList.Items.Count) InputsList.SelectedIndex = target;
    }

    private void Clear_Click(object sender, RoutedEventArgs e) => Vm?.ClearInputs();

    private void WatermarkImage_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        var dlg = new OpenFileDialog { Title = "Imagen de marca", Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dlg.ShowDialog(Window.GetWindow(this)) == true) vm.WatermarkImagePath = dlg.FileName;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm) return;
        if (vm.Tool.OutputIsFolder)
        {
            var folder = new OpenFolderDialog { Title = "Carpeta de salida", InitialDirectory = vm.Output };
            if (folder.ShowDialog(Window.GetWindow(this)) == true) vm.Output = folder.FolderName;
        }
        else
        {
            var file = new SaveFileDialog
            {
                Title = "Archivo de salida",
                Filter = vm.Tool.OutputExtension == "txt" ? "Texto|*.txt" : "PDF|*.pdf",
                FileName = Path.GetFileName(vm.Output),
                InitialDirectory = Path.GetDirectoryName(vm.Output)
            };
            if (file.ShowDialog(Window.GetWindow(this)) == true) vm.Output = file.FileName;
        }
    }

    private void InputsList_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void InputsList_Drop(object sender, DragEventArgs e)
    {
        if (Vm is not { } vm || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var paths = (string[])e.Data.GetData(DataFormats.FileDrop)!;
        vm.AddInputs(paths.Where(File.Exists));
        e.Handled = true;
    }

    /// <summary>Convierte el clic sobre la imagen de la página en coordenadas relativas a la página y pide la palabra.</summary>
    private void PreviewImage_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (Vm is not { } vm || PreviewImageCtl.Source is not System.Windows.Media.Imaging.BitmapSource bmp) return;
        var pos = e.GetPosition(PreviewImageCtl);
        double cw = PreviewImageCtl.ActualWidth, ch = PreviewImageCtl.ActualHeight;
        if (cw <= 0 || ch <= 0 || bmp.PixelWidth <= 0 || bmp.PixelHeight <= 0) return;
        // Stretch=Uniform centra la imagen: calcular el área real que ocupa.
        double scale = Math.Min(cw / bmp.PixelWidth, ch / bmp.PixelHeight);
        double w = bmp.PixelWidth * scale, h = bmp.PixelHeight * scale;
        double fx = (pos.X - (cw - w) / 2) / w;
        double fy = (pos.Y - (ch - h) / 2) / h;
        if (fx < 0 || fx > 1 || fy < 0 || fy > 1) return;
        vm.StartEditAt(fx, fy);
    }

    private static string BuildFilter(ToolDefinition tool)
    {
        var patterns = string.Join(";", tool.AcceptedExtensions.Select(x => "*." + x));
        return $"Archivos compatibles|{patterns}|Todos los archivos|*.*";
    }
}


