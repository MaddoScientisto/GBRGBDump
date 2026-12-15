using Avalonia.Controls;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.ViewModels;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Views;

public partial class GbxCartImportDialog : Window
{
    public GbxCartImportDialog()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is GbxCartImportDialogViewModel viewModel)
        {
            viewModel.CloseRequested -= OnCloseRequested;
            viewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(GbxCartImportRequest? result)
    {
        Close(result);
    }
}