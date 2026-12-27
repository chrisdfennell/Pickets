using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Pickets.Controls
{
    /// <summary>A wrap panel that can put its rows, as one block, in the middle of its width (STYLE-064). The rows
    /// wrap exactly as without it and a last row that isn't full stays under the columns above (STYLE-065).</summary>
    public class TileWrapPanel : WrapPanel
    {
        public static readonly DependencyProperty CenteredProperty = DependencyProperty.Register(
            nameof(Centered), typeof(bool), typeof(TileWrapPanel),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsArrange));

        public bool Centered
        {
            get => (bool)GetValue(CenteredProperty);
            set => SetValue(CenteredProperty, value);
        }

        protected override System.Windows.Size ArrangeOverride(System.Windows.Size finalSize)
        {
            var size = base.ArrangeOverride(finalSize);
            if (!Centered) return size;

            // Whole screen pixels, so the icons stay sharp. (Centering with HorizontalAlignment and layout rounding
            // rounds the width too, and then sometimes fits one tile more in a row than the arrow keys count.)
            double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double shift = Math.Floor((finalSize.Width - DesiredSize.Width) / 2 * scale) / scale; // as wide as the widest row
            if (shift <= 0) return size;
            foreach (UIElement child in InternalChildren)
            {
                var slot = LayoutInformation.GetLayoutSlot((FrameworkElement)child);
                slot.X += shift;
                child.Arrange(slot);
            }
            return size;
        }
    }
}
