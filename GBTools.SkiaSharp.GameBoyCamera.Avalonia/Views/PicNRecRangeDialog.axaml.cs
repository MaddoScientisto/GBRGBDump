using Avalonia.Controls;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.Models;
using GBTools.SkiaSharp.GameBoyCamera.Avalonia.ViewModels;

namespace GBTools.SkiaSharp.GameBoyCamera.Avalonia.Views;

public partial class PicNRecRangeDialog : Window
{
    public PicNRecRangeDialog()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is PicNRecRangeDialogViewModel viewModel)
        {
            viewModel.CloseRequested -= OnCloseRequested;
            viewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(PicNRecDownloadRequest? result)
    {
        Close(result);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }

        base.OnClosed(e);
    }
}