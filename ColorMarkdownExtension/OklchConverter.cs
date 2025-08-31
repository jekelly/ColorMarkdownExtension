namespace WpfApp5
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Windows.Markup;
    using System.Windows.Media;

    public abstract class ColorSpace
    {
        public abstract string Id { get; }
    }

    // string -> tokens -> tree -> eval to color

    public enum TokenType
    {
        ColorFunction,
        FromClause,
        Color,
        ChannelValue,
        Number,
        Percentage,
        Calculation
    }

    public class Token
    {
        public TokenType Type { get; }
        public string Value { get; }
        public Token(TokenType type, string value)
        {
            this.Type = type;
            this.Value = value;
        }

        public static Token[] Tokenize(string input)
        {
            var tokens = new List<Token>();
            input = input.ToLower(CultureInfo.InvariantCulture);
            int position = input.IndexOf('(');
            if (position < 0)
                goto InvalidInput;

            tokens.Add(new Token(TokenType.ColorFunction, input.Substring(0, position++)));
            while (position < input.Length && input[position] == ' ')
                position++;
            if (input.IndexOf("from", position) == position)
            {
                tokens.Add(new Token(TokenType.FromClause, "from"));
                position += "from".Length;
                while (position < input.Length && input[position] == ' ')
                    position++;
                // next token should be a color
                int nextSpace = input.IndexOf(' ', position);
                tokens.Add(new Token(TokenType.Color, input.Substring(position, nextSpace - position).Trim()));
                position = nextSpace;
            }
            while (position < input.Length && input[position] == ' ')
                position++;
            // add channels
            while (position != ')' && position < input.Length)
            {
                int nextSpace = input.IndexOf(' ', position);
                int nextParen = input.IndexOf(')', position);
                if (nextSpace < 0 && nextParen < 0)
                    goto InvalidInput;
                int next = nextSpace >= 0 ? nextSpace : nextParen;
                tokens.Add(new Token(TokenType.ChannelValue, input.Substring(position, next - position).Trim()));
                position = next + 1;
                while (position < input.Length && input[position] == ' ')
                    position++;
            }
        InvalidInput:
            throw new ArgumentException($"Input '{input}' is not a valid color representation.", nameof(input));
        }
    }

    /// <summary>
    /// https://developer.mozilla.org/en-US/docs/Web/CSS/CSS_colors/Relative_colors
    /// </summary>
    class RelativeColorRepresentation
    {
        // expected structure: color-function(from origin-color channel1 channel2 channel3)

        // Reference: https://developer.mozilla.org/en-US/docs/Web/CSS/CSS_colors#functions
        private static readonly string[] ColorFunctions = new string[]
        {
            "rgb",
            "rgba", // alias for rgb
            "hsl",
            "hwb",
            "lab",
            "lch",
            "oklab",
            "oklch",
            "color",
            //"color-mix",
            //"contrast-color",
            //"light-dark",
        };

        public string ColorFunction { get; private set; }
        public Color SourceColor { get; private set; }
        public Color ResolvedColor { get; private set; }

        ///* Absolute values */
        //rgb(255 255 255)
        //rgb(255 255 255 / 50%)
        ///* Relative values */
        //rgb(from green r g b / 0.5)
        //rgb(from #123456 calc(r + 40) calc(g + 40) b)
        //rgb(from hwb(120deg 10% 20%) r g calc(b + 200))
        ///* Legacy 'rgba()' alias */
        //rgba(0 255 255)
        ///* Legacy format */
        //rgb(0, 255, 255)
        //rgb(0, 255, 255, 50%)
        public static RelativeColorRepresentation Parse(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                throw new ArgumentException("Input cannot be null or whitespace.", nameof(input));
            }
            var result = new RelativeColorRepresentation();

            // figure out which color function we're using, throw if invalid
            foreach (var colorFunction in ColorFunctions)
            {
                if (input.StartsWith(colorFunction + "(", StringComparison.OrdinalIgnoreCase))
                {
                    result.ColorFunction = colorFunction;
                    break;
                }
            }

            //Token.Tokenize(input);


            if (result.ColorFunction == null)
            {
                throw new ArgumentException($"Input does not start with a valid color function. Expected one of: {string.Join(", ", ColorFunctions)}", nameof(input));
            }

            // check for a from clause, and parse the origin color and channels if present
            int fromIndex = input.IndexOf("from ", StringComparison.OrdinalIgnoreCase);
            if (fromIndex >= 0)
            {
                int startIndex = fromIndex + "from ".Length;
                int endIndex = input.IndexOf(' ', startIndex);
                if (endIndex < 0)
                {
                    throw new ArgumentException("Input contains a 'from' clause but does not specify an origin color.", nameof(input));
                }
                string originColorString = input.Substring(startIndex, endIndex - startIndex).Trim();
                // resolve the origin color string to a color representation
                var fromColor = ResolveColor(originColorString);
                (var r, var g, var b) = (fromColor.R, fromColor.G, fromColor.B);

                // resolve components from input and origin string
                startIndex = endIndex + 1;
                endIndex = input.IndexOf(' ', endIndex + 1);

                if (endIndex < 0)
                {
                    throw new ArgumentException("Input contains a 'from' clause but does not specify all three color channels.", nameof(input));
                }

                string channel1String = input.Substring(startIndex, endIndex - startIndex).Trim();
                channel1String = channel1String.Replace("r", r.ToString(System.Globalization.CultureInfo.InvariantCulture));

                byte newR = 0;
                if (byte.TryParse(channel1String, out byte channel1Value))
                {
                    newR = channel1Value;
                }
                // TODO: support percentages as double
                else
                {
                    throw new ArgumentException($"Channel 1 value '{channel1String}' is not a valid integer or floating-point number.", nameof(input));
                }

                startIndex = endIndex + 1;
                endIndex = input.IndexOf(' ', endIndex + 1);

                if (endIndex < 0)
                {
                    throw new ArgumentException("Input contains a 'from' clause but does not specify all three color channels.", nameof(input));
                }

                string channel2String = input.Substring(startIndex, endIndex - startIndex).Trim();
                channel2String = channel2String.Replace("g", g.ToString(System.Globalization.CultureInfo.InvariantCulture));

                byte newG = 0;
                if (byte.TryParse(channel2String, out byte channel2Value))
                {
                    newG = channel2Value;
                }
                else
                {
                    throw new ArgumentException($"Channel 2 value '{channel2String}' is not a valid integer or floating-point number.", nameof(input));
                }

                startIndex = endIndex + 1;
                endIndex = input.IndexOf(' ', endIndex + 1);
                if (endIndex < 0)
                {
                    endIndex = input.IndexOf(')', startIndex);
                }

                if (endIndex < 0)
                {
                    throw new ArgumentException("Input contains a 'from' clause but does not specify all three color channels.", nameof(input));
                }

                string channel3String = input.Substring(startIndex, endIndex - startIndex).Trim();
                channel3String = channel3String.Replace("b", b.ToString(System.Globalization.CultureInfo.InvariantCulture));


                byte newB = 0;
                if (byte.TryParse(channel3String, out byte channel3Value))
                {
                    newB = channel3Value;
                }
                else
                {
                    throw new ArgumentException($"Channel 3 value '{channel3String}' is not a valid integer or floating-point number.", nameof(input));
                }

                result.ResolvedColor = Color.FromArgb(255,
                    newR,
                    newG,
                    newB);
            }

            return result;
        }

        private static readonly Lazy<Dictionary<string, Color>> KnownColors = new Lazy<Dictionary<string, Color>>(() => typeof(Colors)
            .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(prop => prop.PropertyType == typeof(Color))
            .ToDictionary(prop => prop.Name, prop => (Color)prop.GetValue(null), StringComparer.OrdinalIgnoreCase));

        private static Color ResolveColor(string originColorString)
        {
            if (originColorString.StartsWith("#"))
            {
                return (Color)ColorConverter.ConvertFromString(originColorString);
            }

            if (KnownColors.Value.TryGetValue(originColorString, out Color knownColor))
            {
                return knownColor;
            }

            // TODO: resolve colors defined recursively with other color functions

            throw new ArgumentException($"Origin color '{originColorString}' is not recognized as a known color or valid hex color.", nameof(originColorString));
        }
    }

    /// <summary>
    /// OKLCH color markup extension for WPF.
    /// L is lightness, C is chroma, and H is hue.
    /// </summary>
    public class RelativeColor : MarkupExtension
    {
        public string Input { get; set; }
        private readonly RelativeColorRepresentation representation;
        private readonly Color color;

        public RelativeColor(string input)
        {
            //this.Input = input;
            this.color = new ColorExpressionParser(input).Parse();
            //return color;
            //this.representation = RelativeColorRepresentation.Parse(input);
        }

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            //return new SolidColorBrush(this.representation.ResolvedColor);
            return new SolidColorBrush(this.color);
        }

        private static (double l, double c, double h) RGBToLCH(double r, double g, double b)
        {
            double l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b;
            double c = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b;
            double h = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b;
            return (l, c, h);
        }

        private static (double r, double g, double b) LCHToRGB(double l, double c, double h)
        {
            double r = 4.0767416621 * l - 3.3077115913 * c + 0.2309699292 * h;
            double g = -1.2684380046 * l + 2.6097574011 * c - 0.3413193965 * h;
            double b = -0.0041960863 * l - 0.7034186147 * c + 1.7076147010 * h;
            return (r, g, b);
        }
    }
}
