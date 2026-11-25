using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using HomeBudget.Services;

namespace HomeBudget.Components
{
    public partial class BarChartControl : UserControl
    {
        private static readonly CultureInfo PlCulture = new("pl-PL");

        private static readonly Brush IncomeBrush = CreateFrozenBrush("#1D9A8E");
        private static readonly Brush IncomeHoverBrush = CreateFrozenBrush("#147D73");
        private static readonly Brush ExpenseBrush = CreateFrozenBrush("#7C5CBF");
        private static readonly Brush ExpenseHoverBrush = CreateFrozenBrush("#6342A8");
        private static readonly Brush GridLineBrush = CreateFrozenBrush("#E2E8F0");
        private static readonly Brush BaselineBrush = CreateFrozenBrush("#CBD5E1");
        private static readonly Brush AxisTextBrush = CreateFrozenBrush("#64748B");
        private static readonly Brush ValueTextBrush = CreateFrozenBrush("#1E293B");
        private static readonly Brush HoverBandBrush = CreateFrozenBrush("#146366F1");
        private static readonly Brush PositiveBrush = CreateFrozenBrush("#15803D");
        private static readonly Brush NegativeBrush = CreateFrozenBrush("#DC2626");

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IReadOnlyList<BarChartEntry>),
                typeof(BarChartControl),
                new PropertyMetadata(null, OnChartPropertyChanged));

        public static readonly DependencyProperty ShowValueLabelsProperty =
            DependencyProperty.Register(
                nameof(ShowValueLabels),
                typeof(bool),
                typeof(BarChartControl),
                new PropertyMetadata(false, OnChartPropertyChanged));

        public static readonly DependencyProperty IsSingleSummaryModeProperty =
            DependencyProperty.Register(
                nameof(IsSingleSummaryMode),
                typeof(bool),
                typeof(BarChartControl),
                new PropertyMetadata(false, OnChartPropertyChanged));

        public static readonly DependencyProperty ShowLegendProperty =
            DependencyProperty.Register(
                nameof(ShowLegend),
                typeof(bool),
                typeof(BarChartControl),
                new PropertyMetadata(true, OnShowLegendChanged));

        public IReadOnlyList<BarChartEntry>? ItemsSource
        {
            get => (IReadOnlyList<BarChartEntry>?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public bool ShowValueLabels
        {
            get => (bool)GetValue(ShowValueLabelsProperty);
            set => SetValue(ShowValueLabelsProperty, value);
        }

        public bool IsSingleSummaryMode
        {
            get => (bool)GetValue(IsSingleSummaryModeProperty);
            set => SetValue(IsSingleSummaryModeProperty, value);
        }

        public bool ShowLegend
        {
            get => (bool)GetValue(ShowLegendProperty);
            set => SetValue(ShowLegendProperty, value);
        }

        public BarChartControl()
        {
            InitializeComponent();
            Loaded += (_, _) => RenderChart();
        }

        private static SolidColorBrush CreateFrozenBrush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private static void OnChartPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is BarChartControl chart)
                chart.RenderChart();
        }

        private static void OnShowLegendChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is BarChartControl chart)
            {
                chart.LegendPanel.Visibility = chart.ShowLegend ? Visibility.Visible : Visibility.Collapsed;
                chart.RenderChart();
            }
        }

        private void ChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            RenderChart();
        }

        private void RenderChart()
        {
            if (ChartCanvas == null) return;
            ChartCanvas.Children.Clear();

            double totalWidth = ChartCanvas.ActualWidth;
            double totalHeight = ChartCanvas.ActualHeight;
            if (totalWidth < 60 || totalHeight < 60) return;

            var items = ItemsSource;
            if (items == null || items.Count == 0)
            {
                EmptyStatePanel.Visibility = Visibility.Visible;
                return;
            }

            decimal maxVal = 0m;
            foreach (var entry in items)
            {
                if (entry.Income > maxVal) maxVal = entry.Income;
                if (entry.Expenses > maxVal) maxVal = entry.Expenses;
            }

            bool isEmpty = maxVal <= 0m;
            EmptyStatePanel.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;

            const double leftMargin = 74.0;
            const double rightMargin = 14.0;
            double topMargin = ShowValueLabels ? 26.0 : 14.0;
            const double bottomMargin = 32.0;

            double plotWidth = totalWidth - leftMargin - rightMargin;
            double plotHeight = totalHeight - topMargin - bottomMargin;
            if (plotWidth < 20 || plotHeight < 20) return;

            double axisMax = isEmpty ? 100.0 : ComputeNiceAxisMax((double)maxVal);
            const int tickCount = 4;

            // Siatka pozioma i etykiety osi Y
            for (int i = 0; i <= tickCount; i++)
            {
                double fraction = (double)i / tickCount;
                double y = topMargin + plotHeight - (fraction * plotHeight);
                double tickValue = axisMax * fraction;

                var line = new Line
                {
                    X1 = leftMargin,
                    X2 = leftMargin + plotWidth,
                    Y1 = y,
                    Y2 = y,
                    Stroke = i == 0 ? BaselineBrush : GridLineBrush,
                    StrokeThickness = i == 0 ? 1.4 : 1.0
                };
                if (i > 0)
                {
                    line.StrokeDashArray = new DoubleCollection { 3, 3 };
                }
                ChartCanvas.Children.Add(line);

                var yLabel = new TextBlock
                {
                    Text = FormatAxisValue(tickValue),
                    FontSize = 10.5,
                    Foreground = AxisTextBrush,
                    TextAlignment = TextAlignment.Right,
                    Width = leftMargin - 10
                };
                Canvas.SetLeft(yLabel, 0);
                Canvas.SetTop(yLabel, y - 7.5);
                ChartCanvas.Children.Add(yLabel);
            }

            if (isEmpty) return;

            if (IsSingleSummaryMode && items.Count == 1)
            {
                RenderSingleSummaryBars(items[0], leftMargin, topMargin, plotWidth, plotHeight, axisMax);
            }
            else
            {
                RenderGroupedBars(items, leftMargin, topMargin, plotWidth, plotHeight, axisMax);
            }
        }

        private void RenderSingleSummaryBars(
            BarChartEntry entry,
            double leftMargin,
            double topMargin,
            double plotWidth,
            double plotHeight,
            double axisMax)
        {
            double slotWidth = plotWidth / 2.0;
            double barWidth = Math.Clamp(slotWidth * 0.46, 28.0, 76.0);
            double baselineY = topMargin + plotHeight;

            var tooltip = BuildTooltip(entry);

            DrawSingleSummaryColumn(
                label: "Przychody",
                value: entry.Income,
                centerX: leftMargin + slotWidth * 0.5,
                barWidth: barWidth,
                baselineY: baselineY,
                plotHeight: plotHeight,
                axisMax: axisMax,
                normalBrush: IncomeBrush,
                hoverBrush: IncomeHoverBrush,
                tooltip: tooltip);

            DrawSingleSummaryColumn(
                label: "Wydatki",
                value: entry.Expenses,
                centerX: leftMargin + slotWidth * 1.5,
                barWidth: barWidth,
                baselineY: baselineY,
                plotHeight: plotHeight,
                axisMax: axisMax,
                normalBrush: ExpenseBrush,
                hoverBrush: ExpenseHoverBrush,
                tooltip: tooltip);
        }

        private void DrawSingleSummaryColumn(
            string label,
            decimal value,
            double centerX,
            double barWidth,
            double baselineY,
            double plotHeight,
            double axisMax,
            Brush normalBrush,
            Brush hoverBrush,
            ToolTip tooltip)
        {
            double barHeight = ComputeBarHeight(value, plotHeight, axisMax);
            double barLeft = centerX - (barWidth / 2.0);

            if (barHeight > 0)
            {
                var bar = new Border
                {
                    Width = barWidth,
                    Height = barHeight,
                    Background = normalBrush,
                    CornerRadius = new CornerRadius(6, 6, 0, 0),
                    ToolTip = tooltip,
                    SnapsToDevicePixels = true
                };
                bar.MouseEnter += (_, _) => bar.Background = hoverBrush;
                bar.MouseLeave += (_, _) => bar.Background = normalBrush;

                Canvas.SetLeft(bar, barLeft);
                Canvas.SetTop(bar, baselineY - barHeight);
                ChartCanvas.Children.Add(bar);
            }

            if (ShowValueLabels)
            {
                var valueText = new TextBlock
                {
                    Text = FormatCompactMoney(value),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ValueTextBrush,
                    TextAlignment = TextAlignment.Center,
                    Width = Math.Max(barWidth + 36, 96)
                };
                Canvas.SetLeft(valueText, centerX - (valueText.Width / 2.0));
                Canvas.SetTop(valueText, baselineY - barHeight - 18);
                ChartCanvas.Children.Add(valueText);
            }

            var xLabel = new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = AxisTextBrush,
                TextAlignment = TextAlignment.Center,
                Width = Math.Max(barWidth + 24, 80)
            };
            Canvas.SetLeft(xLabel, centerX - (xLabel.Width / 2.0));
            Canvas.SetTop(xLabel, baselineY + 8);
            ChartCanvas.Children.Add(xLabel);
        }

        private void RenderGroupedBars(
            IReadOnlyList<BarChartEntry> items,
            double leftMargin,
            double topMargin,
            double plotWidth,
            double plotHeight,
            double axisMax)
        {
            int count = items.Count;
            double groupWidth = plotWidth / count;
            double innerGap = groupWidth >= 26 ? 3.0 : (groupWidth >= 14 ? 1.5 : 0.8);
            double groupPadding = Math.Max(2.0, groupWidth * 0.16);
            double availableForBars = Math.Max(4.0, groupWidth - (groupPadding * 2.0) - innerGap);
            double barWidth = Math.Clamp(availableForBars / 2.0, 2.5, 24.0);
            double pairTotalWidth = (barWidth * 2.0) + innerGap;
            double cornerRadius = barWidth >= 10 ? 4.0 : (barWidth >= 5 ? 2.5 : 1.5);
            double baselineY = topMargin + plotHeight;

            int labelStep = groupWidth < 16 ? 2 : 1;

            for (int i = 0; i < count; i++)
            {
                var entry = items[i];
                double groupLeft = leftMargin + (i * groupWidth);
                double pairLeft = groupLeft + ((groupWidth - pairTotalWidth) / 2.0);

                var tooltip = BuildTooltip(entry);

                // Strefa najechania myszką dla całej grupy (ułatwia podgląd przy małych słupkach)
                var hitBand = new Border
                {
                    Width = Math.Max(4.0, groupWidth - 2.0),
                    Height = plotHeight,
                    Background = Brushes.Transparent,
                    CornerRadius = new CornerRadius(4, 4, 0, 0),
                    ToolTip = tooltip
                };
                Canvas.SetLeft(hitBand, groupLeft + 1.0);
                Canvas.SetTop(hitBand, topMargin);
                ChartCanvas.Children.Add(hitBand);

                Border? incomeBar = null;
                double incomeHeight = ComputeBarHeight(entry.Income, plotHeight, axisMax);
                if (incomeHeight > 0)
                {
                    incomeBar = new Border
                    {
                        Width = barWidth,
                        Height = incomeHeight,
                        Background = IncomeBrush,
                        CornerRadius = new CornerRadius(cornerRadius, cornerRadius, 0, 0),
                        ToolTip = tooltip,
                        SnapsToDevicePixels = true
                    };
                    Canvas.SetLeft(incomeBar, pairLeft);
                    Canvas.SetTop(incomeBar, baselineY - incomeHeight);
                    ChartCanvas.Children.Add(incomeBar);
                }

                Border? expenseBar = null;
                double expenseHeight = ComputeBarHeight(entry.Expenses, plotHeight, axisMax);
                if (expenseHeight > 0)
                {
                    expenseBar = new Border
                    {
                        Width = barWidth,
                        Height = expenseHeight,
                        Background = ExpenseBrush,
                        CornerRadius = new CornerRadius(cornerRadius, cornerRadius, 0, 0),
                        ToolTip = tooltip,
                        SnapsToDevicePixels = true
                    };
                    Canvas.SetLeft(expenseBar, pairLeft + barWidth + innerGap);
                    Canvas.SetTop(expenseBar, baselineY - expenseHeight);
                    ChartCanvas.Children.Add(expenseBar);
                }

                void OnEnter(object s, RoutedEventArgs e)
                {
                    hitBand.Background = HoverBandBrush;
                    if (incomeBar != null) incomeBar.Background = IncomeHoverBrush;
                    if (expenseBar != null) expenseBar.Background = ExpenseHoverBrush;
                }

                void OnLeave(object s, RoutedEventArgs e)
                {
                    hitBand.Background = Brushes.Transparent;
                    if (incomeBar != null) incomeBar.Background = IncomeBrush;
                    if (expenseBar != null) expenseBar.Background = ExpenseBrush;
                }

                hitBand.MouseEnter += OnEnter;
                hitBand.MouseLeave += OnLeave;
                if (incomeBar != null)
                {
                    incomeBar.MouseEnter += OnEnter;
                    incomeBar.MouseLeave += OnLeave;
                }
                if (expenseBar != null)
                {
                    expenseBar.MouseEnter += OnEnter;
                    expenseBar.MouseLeave += OnLeave;
                }

                if (i % labelStep == 0 || i == count - 1)
                {
                    double labelWidth = Math.Max(groupWidth * labelStep, 22.0);
                    var xLabel = new TextBlock
                    {
                        Text = entry.Label,
                        FontSize = count > 15 ? 10.0 : 11.5,
                        FontWeight = count <= 12 ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = AxisTextBrush,
                        TextAlignment = TextAlignment.Center,
                        Width = labelWidth
                    };
                    Canvas.SetLeft(xLabel, groupLeft + (groupWidth / 2.0) - (labelWidth / 2.0));
                    Canvas.SetTop(xLabel, baselineY + 8);
                    ChartCanvas.Children.Add(xLabel);
                }
            }
        }

        private static double ComputeBarHeight(decimal value, double plotHeight, double axisMax)
        {
            if (value <= 0m || axisMax <= 0.0) return 0.0;
            double raw = ((double)value / axisMax) * plotHeight;
            return Math.Min(plotHeight, Math.Max(4.0, raw));
        }

        private static double ComputeNiceAxisMax(double maxValue)
        {
            if (maxValue <= 0) return 100.0;

            double rawStep = maxValue / 4.0;
            double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(rawStep)));
            double normalized = rawStep / magnitude;

            double niceStep = normalized <= 1.0 ? 1.0
                : normalized <= 2.0 ? 2.0
                : normalized <= 2.5 ? 2.5
                : normalized <= 5.0 ? 5.0
                : 10.0;

            double step = niceStep * magnitude;
            return step * 4.0;
        }

        private static string FormatAxisValue(double value)
        {
            if (value <= 0.001) return "0 zł";
            if (value >= 1_000_000.0) return $"{value / 1_000_000.0:0.##} mln";
            if (value >= 10_000.0) return $"{value / 1_000.0:0.#} tys.";
            return $"{value:N0} zł";
        }

        private static string FormatCompactMoney(decimal value)
        {
            if (value >= 1_000_000m) return $"{value / 1_000_000m:0.##} mln zł";
            if (value >= 100_000m) return $"{value / 1_000m:0.#} tys. zł";
            return $"{value:N2} zł";
        }

        private static ToolTip BuildTooltip(BarChartEntry entry)
        {
            var stack = new StackPanel { Margin = new Thickness(2) };

            stack.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(entry.TooltipTitle) ? entry.Label : entry.TooltipTitle,
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = ValueTextBrush,
                Margin = new Thickness(0, 0, 0, 5)
            });

            stack.Children.Add(CreateTooltipRow(IncomeBrush, "Przychody:", $"{entry.Income.ToString("N2", PlCulture)} zł", ValueTextBrush));
            stack.Children.Add(CreateTooltipRow(ExpenseBrush, "Wydatki:", $"{entry.Expenses.ToString("N2", PlCulture)} zł", ValueTextBrush));

            stack.Children.Add(new Border
            {
                Height = 1,
                Background = GridLineBrush,
                Margin = new Thickness(0, 5, 0, 4)
            });

            string balanceStr = entry.Balance >= 0
                ? $"+{entry.Balance.ToString("N2", PlCulture)} zł"
                : $"{entry.Balance.ToString("N2", PlCulture)} zł";

            stack.Children.Add(CreateTooltipRow(
                entry.Balance >= 0 ? PositiveBrush : NegativeBrush,
                "Bilans:",
                balanceStr,
                entry.Balance >= 0 ? PositiveBrush : NegativeBrush));

            return new ToolTip
            {
                Content = stack,
                Background = Brushes.White,
                BorderBrush = BaselineBrush,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8)
            };
        }

        private static UIElement CreateTooltipRow(Brush dotBrush, string label, string value, Brush valueBrush)
        {
            var panel = new DockPanel { Margin = new Thickness(0, 1.5, 0, 1.5) };

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = dotBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
            left.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 11.5,
                Foreground = AxisTextBrush,
                Margin = new Thickness(0, 0, 14, 0)
            });

            var right = new TextBlock
            {
                Text = value,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = valueBrush,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(right, Dock.Right);

            panel.Children.Add(right);
            panel.Children.Add(left);
            return panel;
        }
    }
}
