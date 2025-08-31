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
        private readonly Color color;

        public RelativeColor(string input)
        {
            this.color = new ColorExpressionParser(input).Parse();
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return new SolidColorBrush(this.color);
        }
    }
}
