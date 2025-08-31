namespace ColorMarkdownExtension
{
    using System;
    using System.Windows.Markup;
    using System.Windows.Media;

    /// <summary>
    /// Color Function markup extension for WPF.
    /// Mimics CSS behavior of color-functions like rgb(), hsl(), oklch(), etc.
    /// </summary>
    public class RelativeColor : MarkupExtension
    {
        private readonly Lazy<SolidColorBrush> brush;

        public RelativeColor(string input)
        {
            this.brush = new Lazy<SolidColorBrush>(() =>
            {
                var color = new ColorExpressionParser(input).Parse();
                return new SolidColorBrush(color);
            });
        }

        public override object ProvideValue(IServiceProvider serviceProvider) => this.brush.Value;
    }
}
