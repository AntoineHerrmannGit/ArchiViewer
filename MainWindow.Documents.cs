using ArchiViewer.Shapes;
using Microsoft.Win32;
using Models.Shapes;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace ArchiViewer;

public partial class MainWindow
{
    private void ChooseImage_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedNode is null || _selectedNodeIds.Count != 1 ||
            _selectedNode.Shape == DiagramShapeKind.Text) return;
        var dialog = new OpenFileDialog
        {
            Title = "Choisir une image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|Tous les fichiers|*.*"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var imageData = File.ReadAllBytes(dialog.FileName);
            var bitmap = DecodeImage(imageData);
            _selectedNode.ImageData = imageData;
            _decodedImageCache[_selectedNode.Id] = (imageData, bitmap);
            MarkDirty();
            ImageHint.Text = Path.GetFileName(dialog.FileName) + " (intégrée)";
            UpdateNodeControls([_selectedNode]);
            StatusText.Text = "Image intégrée à la forme";
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ArgumentException or FormatException or InvalidOperationException)
        {
            MessageBox.Show(this, $"Impossible de charger cette image : {ex.Message}", "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RemoveImage_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedNode is null || _selectedNodeIds.Count != 1) return;
        _selectedNode.ImageData = null;
        _decodedImageCache.Remove(_selectedNode.Id);
        MarkDirty();
        UpdateSelection();
        UpdateNodeControls([_selectedNode]);
    }

    private void UpdateDocumentTitle() =>
        DocumentTitle.Text = _currentFile is null
            ? "Diagramme sans titre"
            : Path.GetFileNameWithoutExtension(_currentFile);

    private void New_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard()) return;
        ResetCanvasExtent();
        _document = new DiagramDocument();
        _decodedImageCache.Clear();
        _currentFile = null;
        _selectedNode = null;
        _selectedNodeIds.Clear();
        UpdateDocumentTitle();
        RenderDocument();
        UpdateSelection();
        RecenterDiagram();
        ResetHistory();
        StatusText.Text = "Nouveau diagramme";
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Diagramme ArchiViewer (*.json)|*.json|Tous les fichiers|*.*" };
        if (dialog.ShowDialog(this) != true) return;
        if (!ConfirmDiscard()) return;
        LoadDocumentFromFile(dialog.FileName);
    }

    private void RestoreLastDocument()
    {
        if (!string.IsNullOrWhiteSpace(_userSettings.LastDocumentPath))
            LoadDocumentFromFile(_userSettings.LastDocumentPath);
    }

    private void LoadDocumentFromFile(string fileName)
    {
        try
        {
            var document = _fileService.Load(fileName);
            var decodedImages = new Dictionary<Guid, (byte[] Data, BitmapImage Bitmap)>();
            foreach (var node in document.Nodes)
            {
                if (node.ImageData is { Length: > 0 } imageData)
                    decodedImages[node.Id] = (imageData, DecodeImage(imageData));
            }
            ResetCanvasExtent();
            _document = document;
            _decodedImageCache.Clear();
            foreach (var (nodeId, image) in decodedImages)
                _decodedImageCache[nodeId] = image;
            _currentFile = fileName;
            _selectedNode = null;
            _selectedNodeIds.Clear();
            UpdateDocumentTitle();
            RenderDocument();
            UpdateSelection();
            RecenterDiagram();
            ResetHistory();
            StatusText.Text = $"Ouvert : {Path.GetFileName(fileName)}";
            RememberLastDocument(fileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException or NotSupportedException or ArgumentException or FormatException or InvalidOperationException)
        {
            MessageBox.Show(this, $"Impossible d’ouvrir ce diagramme : {ex.Message}", "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ResetCanvasExtent()
    {
        _isExpandingCanvas = true;
        try
        {
            DiagramCanvas.Width = CanvasInitialWidth;
            DiagramCanvas.Height = CanvasInitialHeight;
            DiagramScrollViewer.UpdateLayout();
        }
        finally
        {
            _isExpandingCanvas = false;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var targetFile = _currentFile;
        if (targetFile is null)
        {
            var dialog = new SaveFileDialog { Filter = "Diagramme ArchiViewer (*.json)|*.json", DefaultExt = ".json", AddExtension = true };
            if (dialog.ShowDialog(this) != true) return;
            targetFile = dialog.FileName;
        }
        var originalTitle = _document.Title;
        try
        {
            if (_document.Title == "Diagramme sans titre")
                _document.Title = Path.GetFileNameWithoutExtension(targetFile);
            var snapshot = _fileService.Save(targetFile, _document);
            _currentFile = targetFile;
            UpdateDocumentTitle();
            RememberLastDocument(targetFile);
            _history.MarkSaved(snapshot);
            _textEditHistoryTimer.Stop();
            _history.EndTextInputCoalescing();
            UpdateHistoryCommands();
            StatusText.Text = $"Enregistré : {Path.GetFileName(_currentFile)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _document.Title = originalTitle;
            MessageBox.Show(this, $"Impossible d’enregistrer le diagramme : {ex.Message}", "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RememberLastDocument(string fileName)
    {
        _userSettings.LastDocumentPath = fileName;
        try
        {
            _userSettingsService.Save(_userSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this,
                $"Le diagramme a été chargé ou enregistré, mais son chemin n’a pas pu être mémorisé : {ex.Message}",
                "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportDot_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "Graphviz DOT (*.dot)|*.dot", DefaultExt = ".dot", AddExtension = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _fileService.ExportDot(dialog.FileName, _document);
            StatusText.Text = $"Export DOT : {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Impossible d’exporter le fichier DOT : {ex.Message}", "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Diagramme ArchiViewer (*.json)|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = _document.Title
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _fileService.ExportJson(dialog.FileName, _document);
            StatusText.Text = $"Export JSON : {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, $"Impossible d’exporter le fichier JSON : {ex.Message}", "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportPng_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Image PNG (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true,
            FileName = _currentFile is null
                ? _document.Title
                : Path.GetFileNameWithoutExtension(_currentFile)
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            ExportDiagramPng(dialog.FileName);
            StatusText.Text = $"Export PNG : {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                  ArgumentException or InvalidOperationException or NotSupportedException)
        {
            MessageBox.Show(this, $"Impossible d’exporter le diagramme en PNG : {ex.Message}",
                "ArchiViewer", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportDiagramPng(string fileName)
    {
        var editorHandles = _edgeControlHandles.Values
            .SelectMany(handles => new FrameworkElement[] { handles.First, handles.Second })
            .Concat(_edgeManhattanHandles.Values)
            .ToList();
        if (_marqueeRectangle is not null)
            editorHandles.Add(_marqueeRectangle);
        var previousVisibility = editorHandles
            .Select(element => (Element: element, element.Visibility))
            .ToArray();
        var previousZoomX = _zoomTransform.ScaleX;
        var previousZoomY = _zoomTransform.ScaleY;
        var previousHorizontalOffset = DiagramScrollViewer.HorizontalOffset;
        var previousVerticalOffset = DiagramScrollViewer.VerticalOffset;
        var previousCanvasExpansionState = _isExpandingCanvas;
        var previousCanvasBackground = DiagramCanvas.Background;

        try
        {
            _isExpandingCanvas = true;
            DiagramCanvas.SetCurrentValue(Panel.BackgroundProperty, Brushes.Transparent);
            foreach (var (element, _) in previousVisibility)
                element.Visibility = Visibility.Collapsed;

            _zoomTransform.ScaleX = 1;
            _zoomTransform.ScaleY = 1;
            DiagramScrollViewer.ScrollToHorizontalOffset(0);
            DiagramScrollViewer.ScrollToVerticalOffset(0);
            DiagramScrollViewer.UpdateLayout();
            DiagramCanvas.UpdateLayout();

            var bounds = Rect.Empty;
            foreach (var node in _document.Nodes)
            {
                bounds.Union(new Rect(node.X, node.Y, node.Width, node.Height));
            }

            foreach (var edgePath in _edgeElements.Values)
            {
                if (edgePath.Data is { } geometry)
                    bounds.Union(geometry.Bounds);
            }

            foreach (var label in _edgeLabelElements.Values)
            {
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var left = Canvas.GetLeft(label);
                var top = Canvas.GetTop(label);
                if (double.IsFinite(left) && double.IsFinite(top))
                    bounds.Union(new Rect(left, top, label.DesiredSize.Width, label.DesiredSize.Height));
            }

            foreach (var arrows in _edgeArrowheads.Values)
            {
                foreach (var arrow in new[] { arrows.Start }.Concat(arrows.Ends))
                {
                    if (arrow.Visibility != Visibility.Visible || arrow.Points.Count == 0)
                        continue;

                    foreach (var point in arrow.Points)
                        bounds.Union(new Rect(point, new Size(0, 0)));
                }
            }

            if (bounds.IsEmpty || !double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height))
                throw new InvalidOperationException("Le diagramme ne contient aucun élément à exporter.");

            const double margin = 32;
            var canvasWidth = (int)Math.Ceiling(DiagramCanvas.ActualWidth);
            var canvasHeight = (int)Math.Ceiling(DiagramCanvas.ActualHeight);
            var cropLeft = Math.Max(0, (int)Math.Floor(bounds.Left));
            var cropTop = Math.Max(0, (int)Math.Floor(bounds.Top));
            var cropRight = Math.Min(canvasWidth, (int)Math.Ceiling(bounds.Right));
            var cropBottom = Math.Min(canvasHeight, (int)Math.Ceiling(bounds.Bottom));
            if (cropRight <= cropLeft || cropBottom <= cropTop)
                throw new InvalidOperationException("Les éléments du diagramme sont hors du canevas.");

            var sourceBitmap = new RenderTargetBitmap(
                canvasWidth, canvasHeight, 96, 96, PixelFormats.Pbgra32);
            sourceBitmap.Render(DiagramCanvas);
            var croppedBitmap = new CroppedBitmap(
                sourceBitmap,
                new Int32Rect(cropLeft, cropTop, cropRight - cropLeft, cropBottom - cropTop));
            croppedBitmap.Freeze();

            var outputWidth = croppedBitmap.PixelWidth + (int)(margin * 2);
            var outputHeight = croppedBitmap.PixelHeight + (int)(margin * 2);
            var contentRect = new Rect(
                margin, margin, croppedBitmap.PixelWidth, croppedBitmap.PixelHeight);
            var exportVisual = new DrawingVisual();
            using (var drawingContext = exportVisual.RenderOpen())
            {
                drawingContext.DrawRectangle(
                    GetThemeBrush("ThemeCanvasSurfaceBrush"),
                    null,
                    new Rect(0, 0, outputWidth, outputHeight));
                drawingContext.DrawImage(croppedBitmap, contentRect);
            }

            var bitmap = new RenderTargetBitmap(
                outputWidth, outputHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(exportVisual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(fileName);
            encoder.Save(stream);
        }
        finally
        {
            DiagramCanvas.SetCurrentValue(Panel.BackgroundProperty, previousCanvasBackground);
            foreach (var (element, visibility) in previousVisibility)
                element.Visibility = visibility;

            _zoomTransform.ScaleX = previousZoomX;
            _zoomTransform.ScaleY = previousZoomY;
            _isExpandingCanvas = true;
            DiagramScrollViewer.UpdateLayout();
            DiagramScrollViewer.ScrollToHorizontalOffset(previousHorizontalOffset);
            DiagramScrollViewer.ScrollToVerticalOffset(previousVerticalOffset);
            DiagramScrollViewer.UpdateLayout();
            _isExpandingCanvas = previousCanvasExpansionState;
        }
    }

    private bool ConfirmDiscard() => !_history.IsDirty || MessageBox.Show(
        this, "Abandonner les modifications non enregistrées ?",
        "ArchiViewer", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
}
