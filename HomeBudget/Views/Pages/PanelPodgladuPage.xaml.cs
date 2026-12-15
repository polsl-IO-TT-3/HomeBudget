using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using HomeBudget.Components;
using HomeBudget.Models;

namespace HomeBudget
{
    public partial class PanelPodgladuPage : Page
    {
        private readonly DashboardViewModel _viewModel;
        private UniformGrid? _categoryCardsGrid;

        public PanelPodgladuPage(DashboardViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;
        }

        private void CategoryCardsGrid_Loaded(object sender, RoutedEventArgs e)
        {
            _categoryCardsGrid = sender as UniformGrid;
            UpdateCategoryCardsColumns();
        }

        private void OverviewScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCategoryCardsColumns();
        }

        private void UpdateCategoryCardsColumns()
        {
            if (_categoryCardsGrid == null || OverviewScrollViewer == null) return;

            double width = OverviewScrollViewer.ActualWidth;
            int targetColumns = width >= 1340 ? 3 : (width >= 760 ? 2 : 1);
            if (_categoryCardsGrid.Columns != targetColumns)
            {
                _categoryCardsGrid.Columns = targetColumns;
            }
        }

        private void OverviewScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is not ScrollViewer outerScrollViewer) return;

            var innerScrollViewer = FindInnerScrollViewer(e.OriginalSource as DependencyObject, outerScrollViewer);
            if (innerScrollViewer != null && innerScrollViewer.ScrollableHeight > 0)
            {
                bool scrollingUp = e.Delta > 0;
                bool canInnerScroll = scrollingUp
                    ? innerScrollViewer.VerticalOffset > 0
                    : innerScrollViewer.VerticalOffset < innerScrollViewer.ScrollableHeight;

                if (canInnerScroll)
                    return;
            }

            double newOffset = outerScrollViewer.VerticalOffset - (e.Delta * 0.4);
            outerScrollViewer.ScrollToVerticalOffset(newOffset);
            e.Handled = true;
        }

        private static ScrollViewer? FindInnerScrollViewer(DependencyObject? current, ScrollViewer outerScrollViewer)
        {
            while (current != null && !ReferenceEquals(current, outerScrollViewer))
            {
                if (current is ScrollViewer sv)
                    return sv;

                current = current is Visual or System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }

            return null;
        }

        private void CategoryCard_CardReordered(object? sender, CardReorderEventArgs e)
        {
            if (e.SourceData is KafelekKategorii source && e.TargetData is KafelekKategorii target)
            {
                _viewModel.MoveCategoryCard(source.CategoryId, target.CategoryId);
            }
        }
    }
}
