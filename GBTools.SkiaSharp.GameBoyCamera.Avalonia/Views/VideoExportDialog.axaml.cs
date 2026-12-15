using Avalonia.Controls;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.ViewModels;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Views;

public partial class VideoExportDialog : Window
{
    public VideoExportDialog()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is VideoExportDialogViewModel viewModel)
        {
            viewModel.CloseRequested -= OnCloseRequested;
            viewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(VideoExportRequest? result)
    {
        Close(result);
    }
}