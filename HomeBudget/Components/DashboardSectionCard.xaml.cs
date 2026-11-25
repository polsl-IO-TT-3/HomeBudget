using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace HomeBudget.Components
{
    public class CardReorderEventArgs : EventArgs
    {
        public object? SourceData { get; }
        public object? TargetData { get; }

        public CardReorderEventArgs(object? sourceData, object? targetData)
        {
            SourceData = sourceData;
            TargetData = targetData;
        }
    }

    [ContentProperty(nameof(CardContent))]
    public partial class DashboardSectionCard : UserControl
    {
        private const string DragDataFormat = "HomeBudget_CategoryCardDrag";
        private Point _dragStartPoint;
        private bool _isPointerDownOnHeader;

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(DashboardSectionCard), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty HeaderBackgroundProperty =
            DependencyProperty.Register(nameof(HeaderBackground), typeof(Brush), typeof(DashboardSectionCard),
                new PropertyMetadata(new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D8CEF0"))));

        public static readonly DependencyProperty HeaderForegroundProperty =
            DependencyProperty.Register(nameof(HeaderForeground), typeof(Brush), typeof(DashboardSectionCard),
                new PropertyMetadata(Brushes.White));

        public static readonly DependencyProperty TotalTextProperty =
            DependencyProperty.Register(nameof(TotalText), typeof(string), typeof(DashboardSectionCard),
                new PropertyMetadata(null, OnTotalTextChanged));

        public static readonly DependencyProperty CardContentProperty =
            DependencyProperty.Register(nameof(CardContent), typeof(object), typeof(DashboardSectionCard), new PropertyMetadata(null));

        public static readonly DependencyProperty IsDraggableHeaderProperty =
            DependencyProperty.Register(nameof(IsDraggableHeader), typeof(bool), typeof(DashboardSectionCard), new PropertyMetadata(false));

        public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public Brush HeaderBackground { get => (Brush)GetValue(HeaderBackgroundProperty); set => SetValue(HeaderBackgroundProperty, value); }
        public Brush HeaderForeground { get => (Brush)GetValue(HeaderForegroundProperty); set => SetValue(HeaderForegroundProperty, value); }
        public string? TotalText { get => (string?)GetValue(TotalTextProperty); set => SetValue(TotalTextProperty, value); }
        public object? CardContent { get => GetValue(CardContentProperty); set => SetValue(CardContentProperty, value); }
        public bool IsDraggableHeader { get => (bool)GetValue(IsDraggableHeaderProperty); set => SetValue(IsDraggableHeaderProperty, value); }

        public Visibility FooterVisibility => string.IsNullOrEmpty(TotalText) ? Visibility.Collapsed : Visibility.Visible;

        public event EventHandler<CardReorderEventArgs>? CardReordered;

        public DashboardSectionCard()
        {
            InitializeComponent();
        }

        private static void OnTotalTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DashboardSectionCard card)
            {
                card.InvalidateVisual();
            }
        }

        private void HeaderBorder_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsDraggableHeader) return;
            _dragStartPoint = e.GetPosition(null);
            _isPointerDownOnHeader = true;
        }

        private void HeaderBorder_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isPointerDownOnHeader = false;
        }

        private void HeaderBorder_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!IsDraggableHeader || !_isPointerDownOnHeader || e.LeftButton != MouseButtonState.Pressed)
                return;

            Point currentPos = e.GetPosition(null);
            Vector diff = _dragStartPoint - currentPos;

            if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
            {
                _isPointerDownOnHeader = false;
                if (DataContext != null)
                {
                    var data = new DataObject(DragDataFormat, DataContext);
                    DragDrop.DoDragDrop(this, data, DragDropEffects.Move);
                }
            }
        }

        private void SetDropHighlight(bool active)
        {
            if (active)
            {
                CardRootBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4F46E5"));
                CardRootBorder.BorderThickness = new Thickness(2.2);
            }
            else
            {
                CardRootBorder.ClearValue(Border.BorderBrushProperty);
                CardRootBorder.ClearValue(Border.BorderThicknessProperty);
            }
        }

        private void CardRootBorder_PreviewDragOver(object sender, DragEventArgs e)
        {
            if (!IsDraggableHeader || !e.Data.GetDataPresent(DragDataFormat))
            {
                e.Effects = DragDropEffects.None;
                return;
            }

            object? source = e.Data.GetData(DragDataFormat);
            if (source != null && !ReferenceEquals(source, DataContext))
            {
                SetDropHighlight(true);
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                SetDropHighlight(false);
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        }

        private void CardRootBorder_PreviewDragLeave(object sender, DragEventArgs e)
        {
            SetDropHighlight(false);
        }

        private void CardRootBorder_PreviewDrop(object sender, DragEventArgs e)
        {
            SetDropHighlight(false);

            if (!IsDraggableHeader || !e.Data.GetDataPresent(DragDataFormat))
                return;

            object? source = e.Data.GetData(DragDataFormat);
            if (source != null && DataContext != null && !ReferenceEquals(source, DataContext))
            {
                CardReordered?.Invoke(this, new CardReorderEventArgs(source, DataContext));
                e.Handled = true;
            }
        }
    }
}
