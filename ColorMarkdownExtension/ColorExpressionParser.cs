namespace ColorMarkdownExtension
{
    using System;
    using System.Linq;
    using System.Windows.Media;

    // expected structure:
    // expression = color-function "(" ("from" origin-color)? (number | percentage | "calc(" channel1 channel2 channel3)
    // color-function = "rgb" | "rgba" | "hsl" | "hsla" | "hsv" | "hsva"
    // number = [0-9]+
    // percentage = [0-9]+ "%"
    // origin-color = "red" | "green" | "blue" | "cyan" | "magenta" | "yellow" | "black" | "white"
    internal class ColorExpressionParser
    {
        private readonly ReadOnlyMemory<char> span;
        private int position;

        public ColorExpressionParser(string input)
        {
            this.span = input.AsMemory();
            this.position = -1;
        }

        private void SkipWhitespace()
        {
            while (this.position < this.span.Length - 1 && char.IsWhiteSpace(this.span.Span[this.position + 1]))
                this.position++;
        }

        public void AssertEnd()
        {
            if (this.position < this.span.Length - 1)
                throw new ParseException("Unexpected characters at the end of the input.");
        }

        public Color Parse()
        {
            var color = this.ParseColorExpression();
            this.AssertEnd();
            return color;
        }

        private Color ParseColorExpression()
        {
            this.SkipWhitespace();
            if (this.MaybeString("rgba"))
                return this.ParseRgba();
            else if (this.MaybeString("rgb"))
                return this.ParseRgba();
            //else if (this.MaybeString("hsl"))
            //    return this.ParseHsl();
            //else if (this.MaybeString("hsla"))
            //    return this.ParseHsla();
            //else if (this.MaybeString("hsv"))
            //    return this.ParseHsv();
            //else if (this.MaybeString("hsva"))
            //    return this.ParseHsva();
            else
                throw new ParseException("Expected a color function (rgb, rgba, hsl, hsla, hsv, hsva).");
        }

        private bool MaybeString(string str)
        {
            this.SkipWhitespace();
            if (this.position + str.Length < this.span.Length &&
                this.span.Span.Slice(this.position + 1, str.Length).SequenceEqual(str.AsSpan()))
            {
                this.position += str.Length;
                return true;
            }
            return false;
        }

        private void String(string str)
        {
            this.SkipWhitespace();
            if (this.position + str.Length < this.span.Length &&
                this.span.Span.Slice(this.position + 1, str.Length).SequenceEqual(str.AsSpan()))
                this.position += str.Length;
            else
                throw new ParseException($"Expected '{str}'.");
        }

        private Color ParseRgba()
        {
            byte r = 0, g = 0, b = 0, a = 255;

            this.String("(");
            this.SkipWhitespace();
            if (this.MaybeString("from"))
            {
                // handle from

            }
            else
            {
                r = this.ParseNumberOrPercentage();
                this.MaybeString(",");
                g = this.ParseNumberOrPercentage();
                this.MaybeString(",");
                b = this.ParseNumberOrPercentage();
                if (this.MaybeString("/") || this.MaybeString(","))
                {
                    a = this.ParseNumberOrPercentage();
                }
                this.String(")");
                return Color.FromArgb(a, r, g, b);
            }

            throw new ParseException("RGB parsing with 'from' is not implemented yet.");
        }

        private byte ParseNumberOrPercentage()
        {
            this.SkipWhitespace();
            int start = this.position + 1;
            while (this.position < this.span.Length - 1 && char.IsDigit(this.span.Span[this.position + 1]))
                this.position++;
            if (start == this.position + 1)
                throw new ParseException("Expected a number or percentage.");
            var numberStr = this.span.Span.Slice(start, this.position - start + 1).ToString();
            if (this.position < this.span.Length - 1 && this.span.Span[this.position + 1] == '%')
            {
                this.position++;
                var percentage = double.Parse(numberStr);
                return (byte)(percentage / 100.0 * 255.0);
            }
            else
            {
                return byte.Parse(numberStr);
            }
        }
    }

    public class ParseException : Exception
    {
        public ParseException(string message) : base(message)
        {
        }
    }
}
