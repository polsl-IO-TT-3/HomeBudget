using System.Windows;
using System.Windows.Controls;

namespace HomeBudget.Components;

/// <summary>Distributes tiles evenly between rows and fills the available width of each row.</summary>
public sealed class TilePanel : Panel
{
    public double PreferredTileWidth { get; set; } = 220;

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsPositiveInfinity(availableSize.Width)
            ? PreferredTileWidth * InternalChildren.Count
            : availableSize.Width;
        return new Size(width, LayoutRows(width, arrange: false));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutRows(finalSize.Width, arrange: true);
        return finalSize;
    }

    private double LayoutRows(double width, bool arrange)
    {
        int count = InternalChildren.Count;
        if (count == 0) return 0;

        int columns = (int)Math.Clamp(Math.Floor(width / PreferredTileWidth), 1, count);
        int rows = (count + columns - 1) / columns;
        double top = 0;
        int first = 0;

        for (int row = 0; row < rows; row++)
        {
            int length = count / rows + (row < count % rows ? 1 : 0);
            double tileWidth = width / length;
            double height = 0;
            for (int i = first; i < first + length; i++)
            {
                var child = InternalChildren[i];
                if (!arrange) child.Measure(new Size(tileWidth, double.PositiveInfinity));
                height = Math.Max(height, child.DesiredSize.Height);
            }

            if (arrange)
            {
                for (int i = 0; i < length; i++)
                    InternalChildren[first + i].Arrange(new Rect(i * tileWidth, top, tileWidth, height));
            }

            first += length;
            top += height;
        }

        return top;
    }
}
