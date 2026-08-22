using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DMM_Line.Controls
{
    public enum SegmentDisplayStyle
    {
        SevenSegment,
        FourteenSegment,
        DotMatrix
    }

    public sealed class SevenSegmentText : Control
    {
        [Flags]
        private enum Segment7 : byte
        {
            None = 0,
            A = 1 << 0,
            B = 1 << 1,
            C = 1 << 2,
            D = 1 << 3,
            E = 1 << 4,
            F = 1 << 5,
            G = 1 << 6
        }

        [Flags]
        private enum Segment14 : ushort
        {
            None = 0,
            A = 1 << 0,
            B = 1 << 1,
            C = 1 << 2,
            D = 1 << 3,
            E = 1 << 4,
            F = 1 << 5,
            G1 = 1 << 6,
            G2 = 1 << 7,
            H = 1 << 8,
            I = 1 << 9,
            J = 1 << 10,
            K = 1 << 11,
            L = 1 << 12,
            M = 1 << 13
        }

        private static readonly IReadOnlyDictionary<char, Segment7> SevenSegmentMap = new Dictionary<char, Segment7>
        {
            ['0'] = Segment7.A | Segment7.B | Segment7.C | Segment7.D | Segment7.E | Segment7.F,
            ['1'] = Segment7.B | Segment7.C,
            ['2'] = Segment7.A | Segment7.B | Segment7.D | Segment7.E | Segment7.G,
            ['3'] = Segment7.A | Segment7.B | Segment7.C | Segment7.D | Segment7.G,
            ['4'] = Segment7.B | Segment7.C | Segment7.F | Segment7.G,
            ['5'] = Segment7.A | Segment7.C | Segment7.D | Segment7.F | Segment7.G,
            ['6'] = Segment7.A | Segment7.C | Segment7.D | Segment7.E | Segment7.F | Segment7.G,
            ['7'] = Segment7.A | Segment7.B | Segment7.C,
            ['8'] = Segment7.A | Segment7.B | Segment7.C | Segment7.D | Segment7.E | Segment7.F | Segment7.G,
            ['9'] = Segment7.A | Segment7.B | Segment7.C | Segment7.D | Segment7.F | Segment7.G,
            ['A'] = Segment7.A | Segment7.B | Segment7.C | Segment7.E | Segment7.F | Segment7.G,
            ['C'] = Segment7.A | Segment7.D | Segment7.E | Segment7.F,
            ['E'] = Segment7.A | Segment7.D | Segment7.E | Segment7.F | Segment7.G,
            ['H'] = Segment7.B | Segment7.C | Segment7.E | Segment7.F | Segment7.G,
            ['O'] = Segment7.A | Segment7.B | Segment7.C | Segment7.D | Segment7.E | Segment7.F,
            ['U'] = Segment7.B | Segment7.C | Segment7.D | Segment7.E | Segment7.F,
            ['V'] = Segment7.C | Segment7.D | Segment7.E,
            ['-'] = Segment7.G,
            ['_'] = Segment7.D,
            [' '] = Segment7.None
        };

        private static readonly IReadOnlyDictionary<char, Segment14> FourteenSegmentMap = new Dictionary<char, Segment14>
        {
            ['0'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.E | Segment14.F | Segment14.J | Segment14.K,
            ['1'] = Segment14.B | Segment14.C,
            ['2'] = Segment14.A | Segment14.B | Segment14.D | Segment14.E | Segment14.G1 | Segment14.G2,
            ['3'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.G1 | Segment14.G2,
            ['4'] = Segment14.B | Segment14.C | Segment14.F | Segment14.G1 | Segment14.G2,
            ['5'] = Segment14.A | Segment14.C | Segment14.D | Segment14.F | Segment14.G1 | Segment14.G2,
            ['6'] = Segment14.A | Segment14.C | Segment14.D | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['7'] = Segment14.A | Segment14.B | Segment14.C,
            ['8'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['9'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.F | Segment14.G1 | Segment14.G2,
            ['A'] = Segment14.A | Segment14.B | Segment14.C | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['B'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.G2 | Segment14.I | Segment14.L,
            ['C'] = Segment14.A | Segment14.D | Segment14.E | Segment14.F,
            ['D'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.I | Segment14.L,
            ['E'] = Segment14.A | Segment14.D | Segment14.E | Segment14.F | Segment14.G1,
            ['F'] = Segment14.A | Segment14.E | Segment14.F | Segment14.G1,
            ['G'] = Segment14.A | Segment14.C | Segment14.D | Segment14.E | Segment14.F | Segment14.G2,
            ['H'] = Segment14.B | Segment14.C | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['I'] = Segment14.A | Segment14.D | Segment14.I | Segment14.L,
            ['J'] = Segment14.B | Segment14.C | Segment14.D,
            ['K'] = Segment14.E | Segment14.F | Segment14.G1 | Segment14.J | Segment14.M,
            ['L'] = Segment14.D | Segment14.E | Segment14.F,
            ['M'] = Segment14.B | Segment14.C | Segment14.E | Segment14.F | Segment14.H | Segment14.J,
            ['N'] = Segment14.B | Segment14.C | Segment14.E | Segment14.F | Segment14.H | Segment14.M,
            ['O'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.E | Segment14.F,
            ['P'] = Segment14.A | Segment14.B | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['Q'] = Segment14.A | Segment14.B | Segment14.C | Segment14.D | Segment14.E | Segment14.F | Segment14.M,
            ['R'] = Segment14.A | Segment14.B | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2 | Segment14.M,
            ['S'] = Segment14.A | Segment14.C | Segment14.D | Segment14.F | Segment14.G1 | Segment14.G2,
            ['T'] = Segment14.A | Segment14.I | Segment14.L,
            ['U'] = Segment14.B | Segment14.C | Segment14.D | Segment14.E | Segment14.F,
            ['V'] = Segment14.E | Segment14.F | Segment14.J | Segment14.K,
            ['W'] = Segment14.B | Segment14.C | Segment14.E | Segment14.F | Segment14.K | Segment14.M,
            ['X'] = Segment14.H | Segment14.J | Segment14.K | Segment14.M,
            ['Y'] = Segment14.H | Segment14.J | Segment14.L,
            ['Z'] = Segment14.A | Segment14.D | Segment14.J | Segment14.K,
            ['a'] = Segment14.D | Segment14.E | Segment14.G1 | Segment14.L,
            ['b'] = Segment14.D | Segment14.E | Segment14.F | Segment14.G1 | Segment14.M,
            ['c'] = Segment14.D | Segment14.E | Segment14.G1 | Segment14.G2,
            ['d'] = Segment14.B | Segment14.C | Segment14.D | Segment14.G2 | Segment14.K,
            ['e'] = Segment14.D | Segment14.E | Segment14.G1 | Segment14.K,
            ['f'] = Segment14.A | Segment14.E | Segment14.F | Segment14.G1 | Segment14.G2,
            ['g'] = Segment14.B | Segment14.C | Segment14.D | Segment14.G2 | Segment14.J,
            ['h'] = Segment14.E | Segment14.F | Segment14.G1 | Segment14.L,
            ['i'] = Segment14.L,
            ['j'] = Segment14.E | Segment14.I | Segment14.K,
            ['k'] = Segment14.I | Segment14.J | Segment14.L | Segment14.M,
            ['l'] = Segment14.E | Segment14.F,
            ['m'] = Segment14.C | Segment14.E | Segment14.G1 | Segment14.G2 | Segment14.L,
            ['n'] = Segment14.E | Segment14.G1 | Segment14.L,
            ['o'] = Segment14.C | Segment14.D | Segment14.E | Segment14.G1 | Segment14.G2,
            ['p'] = Segment14.E | Segment14.F | Segment14.G1 | Segment14.H,
            ['q'] = Segment14.B | Segment14.C | Segment14.G2 | Segment14.J,
            ['r'] = Segment14.E | Segment14.G1,
            ['s'] = Segment14.D | Segment14.G2 | Segment14.M,
            ['t'] = Segment14.D | Segment14.E | Segment14.F | Segment14.G1,
            ['u'] = Segment14.C | Segment14.D | Segment14.E,
            ['v'] = Segment14.E | Segment14.K,
            ['w'] = Segment14.C | Segment14.E | Segment14.K | Segment14.M,
            ['x'] = Segment14.G1 | Segment14.G2 | Segment14.K | Segment14.M,
            ['y'] = Segment14.B | Segment14.C | Segment14.D | Segment14.G2 | Segment14.I,
            ['z'] = Segment14.D | Segment14.G1 | Segment14.K,
            ['+'] = Segment14.G1 | Segment14.G2 | Segment14.I | Segment14.L,
            ['/'] = Segment14.J | Segment14.K,
            ['|'] = Segment14.I | Segment14.L,
            ['-'] = Segment14.G1 | Segment14.G2,
            [' '] = Segment14.None
        };

        private static readonly IReadOnlyDictionary<char, string[]> DotMatrixMap = new Dictionary<char, string[]>
        {
            ['0'] = ["11111", "10001", "10011", "10101", "11001", "10001", "11111"],
            ['1'] = ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
            ['2'] = ["11110", "00001", "00001", "11110", "10000", "10000", "11111"],
            ['3'] = ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
            ['4'] = ["10010", "10010", "10010", "11111", "00010", "00010", "00010"],
            ['5'] = ["11111", "10000", "10000", "11110", "00001", "00001", "11110"],
            ['6'] = ["01111", "10000", "10000", "11110", "10001", "10001", "01110"],
            ['7'] = ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
            ['8'] = ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
            ['9'] = ["01110", "10001", "10001", "01111", "00001", "00001", "11110"],
            ['A'] = ["01110", "10001", "10001", "11111", "10001", "10001", "10001"],
            ['B'] = ["11110", "10001", "10001", "11110", "10001", "10001", "11110"],
            ['C'] = ["01111", "10000", "10000", "10000", "10000", "10000", "01111"],
            ['D'] = ["11110", "10001", "10001", "10001", "10001", "10001", "11110"],
            ['E'] = ["11111", "10000", "10000", "11110", "10000", "10000", "11111"],
            ['F'] = ["11111", "10000", "10000", "11110", "10000", "10000", "10000"],
            ['G'] = ["01111", "10000", "10000", "10011", "10001", "10001", "01111"],
            ['H'] = ["10001", "10001", "10001", "11111", "10001", "10001", "10001"],
            ['I'] = ["11111", "00100", "00100", "00100", "00100", "00100", "11111"],
            ['J'] = ["00111", "00010", "00010", "00010", "10010", "10010", "01100"],
            ['K'] = ["10001", "10010", "10100", "11000", "10100", "10010", "10001"],
            ['L'] = ["10000", "10000", "10000", "10000", "10000", "10000", "11111"],
            ['M'] = ["10001", "11011", "10101", "10101", "10001", "10001", "10001"],
            ['N'] = ["10001", "11001", "10101", "10011", "10001", "10001", "10001"],
            ['O'] = ["01110", "10001", "10001", "10001", "10001", "10001", "01110"],
            ['P'] = ["11110", "10001", "10001", "11110", "10000", "10000", "10000"],
            ['Q'] = ["01110", "10001", "10001", "10001", "10101", "10010", "01101"],
            ['R'] = ["11110", "10001", "10001", "11110", "10100", "10010", "10001"],
            ['S'] = ["01111", "10000", "10000", "01110", "00001", "00001", "11110"],
            ['T'] = ["11111", "00100", "00100", "00100", "00100", "00100", "00100"],
            ['U'] = ["10001", "10001", "10001", "10001", "10001", "10001", "01110"],
            ['V'] = ["10001", "10001", "10001", "10001", "10001", "01010", "00100"],
            ['W'] = ["10001", "10001", "10001", "10101", "10101", "10101", "01010"],
            ['X'] = ["10001", "10001", "01010", "00100", "01010", "10001", "10001"],
            ['Y'] = ["10001", "10001", "01010", "00100", "00100", "00100", "00100"],
            ['Z'] = ["11111", "00001", "00010", "00100", "01000", "10000", "11111"],
            ['-'] = ["00000", "00000", "00000", "11111", "00000", "00000", "00000"],
            ['_'] = ["00000", "00000", "00000", "00000", "00000", "00000", "11111"],
            [' '] = ["00000", "00000", "00000", "00000", "00000", "00000", "00000"]
        };

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(
                nameof(Text),
                typeof(string),
                typeof(SevenSegmentText),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CharacterSpacingProperty =
            DependencyProperty.Register(
                nameof(CharacterSpacing),
                typeof(double),
                typeof(SevenSegmentText),
                new FrameworkPropertyMetadata(0.14d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty DisplayStyleProperty =
            DependencyProperty.Register(
                nameof(DisplayStyle),
                typeof(SegmentDisplayStyle),
                typeof(SevenSegmentText),
                new FrameworkPropertyMetadata(SegmentDisplayStyle.SevenSegment, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ElectricalSuffixScaleProperty =
            DependencyProperty.Register(
                nameof(ElectricalSuffixScale),
                typeof(double),
                typeof(SevenSegmentText),
                new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

        static SevenSegmentText()
        {
            ForegroundProperty.OverrideMetadata(typeof(SevenSegmentText), new FrameworkPropertyMetadata(Brushes.DeepSkyBlue, FrameworkPropertyMetadataOptions.AffectsRender));
            FontSizeProperty.OverrideMetadata(typeof(SevenSegmentText), new FrameworkPropertyMetadata(24d, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
        }

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public double CharacterSpacing
        {
            get => (double)GetValue(CharacterSpacingProperty);
            set => SetValue(CharacterSpacingProperty, value);
        }

        public SegmentDisplayStyle DisplayStyle
        {
            get => (SegmentDisplayStyle)GetValue(DisplayStyleProperty);
            set => SetValue(DisplayStyleProperty, value);
        }

        public double ElectricalSuffixScale
        {
            get => (double)GetValue(ElectricalSuffixScaleProperty);
            set => SetValue(ElectricalSuffixScaleProperty, value);
        }

        protected override Size MeasureOverride(Size constraint)
        {
            Size desired = ComputeDesiredSize();
            double width = double.IsInfinity(constraint.Width) ? desired.Width : Math.Min(desired.Width, constraint.Width);
            double height = double.IsInfinity(constraint.Height) ? desired.Height : Math.Min(desired.Height, constraint.Height);
            return new Size(width, height);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            string text = Text ?? string.Empty;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            SegmentDisplayStyle displayStyle = DisplayStyle;
            double characterHeight = GetCharacterHeight(displayStyle);
            double characterWidth = GetCharacterWidth(characterHeight, displayStyle);
            double spacing = characterWidth * CharacterSpacing;
            double suffixScale = Math.Clamp(ElectricalSuffixScale, 0.1d, 1d);
            int suffixStart = GetElectricalSuffixStart(text, suffixScale);
            double totalWidth = ComputeTextWidth(text, characterWidth, spacing, suffixStart, suffixScale);
            double x = 0d;
            double y = Math.Max(0d, (RenderSize.Height - characterHeight) / 2d);

            if (HorizontalContentAlignment == HorizontalAlignment.Center)
            {
                x = Math.Max(0d, (RenderSize.Width - totalWidth) / 2d);
            }
            else if (HorizontalContentAlignment == HorizontalAlignment.Right)
            {
                x = Math.Max(0d, RenderSize.Width - totalWidth);
            }

            Brush activeBrush = Foreground ?? Brushes.DeepSkyBlue;

            for (int index = 0; index < text.Length; index++)
            {
                char raw = text[index];
                char c = NormalizeCharacter(raw);
                double scale = index >= suffixStart ? suffixScale : 1d;
                double scaledWidth = characterWidth * scale;
                double scaledHeight = characterHeight * scale;
                double scaledY = scale < 1d
                    ? y + (characterHeight * 0.9d) - scaledHeight
                    : y;
                double nextScale = index + 1 < text.Length && index + 1 >= suffixStart ? suffixScale : 1d;
                double trailingSpacing = index < text.Length - 1 ? spacing * Math.Min(scale, nextScale) : 0d;

                if (c == '.')
                {
                    DrawDot(drawingContext, x, scaledY, scaledWidth, scaledHeight, activeBrush);
                    x += GetAdvance(raw) * scaledWidth + trailingSpacing;
                    continue;
                }

                if (c == ':')
                {
                    DrawColon(drawingContext, x, scaledY, scaledWidth, scaledHeight, activeBrush);
                    x += GetAdvance(raw) * scaledWidth + trailingSpacing;
                    continue;
                }

                if (displayStyle == SegmentDisplayStyle.DotMatrix)
                {
                    char dotMatrixCharacter = char.ToUpperInvariant(c);
                    string[] glyph = DotMatrixMap.TryGetValue(dotMatrixCharacter, out string[]? dotGlyph) ? dotGlyph : DotMatrixMap[' '];
                    DrawDotMatrixCharacter(drawingContext, x, scaledY, scaledWidth, scaledHeight, glyph, activeBrush);
                }
                else if (displayStyle == SegmentDisplayStyle.FourteenSegment)
                {
                    if (!TryDrawSpecialSegmentCharacter(drawingContext, c, x, scaledY, scaledWidth, scaledHeight, activeBrush))
                    {
                        Segment14 litSegments = ResolveFourteenSegments(c);
                        DrawFourteenSegmentCharacter(drawingContext, x, scaledY, scaledWidth, scaledHeight, litSegments, activeBrush);
                    }
                }
                else
                {
                    char sevenSegmentCharacter = char.ToUpperInvariant(c);
                    Segment7 litSegments = SevenSegmentMap.TryGetValue(sevenSegmentCharacter, out Segment7 segment7) ? segment7 : SevenSegmentMap[' '];
                    DrawSevenSegmentCharacter(drawingContext, x, scaledY, scaledWidth, scaledHeight, litSegments, activeBrush, FontWeight);
                }

                x += GetAdvance(raw) * scaledWidth + trailingSpacing;
            }
        }

        private Size ComputeDesiredSize()
        {
            SegmentDisplayStyle displayStyle = DisplayStyle;
            double characterHeight = GetCharacterHeight(displayStyle);
            double characterWidth = GetCharacterWidth(characterHeight, displayStyle);
            double spacing = characterWidth * CharacterSpacing;
            string text = Text ?? string.Empty;
            double suffixScale = Math.Clamp(ElectricalSuffixScale, 0.1d, 1d);
            int suffixStart = GetElectricalSuffixStart(text, suffixScale);
            double width = string.IsNullOrEmpty(text)
                ? characterWidth
                : ComputeTextWidth(text, characterWidth, spacing, suffixStart, suffixScale);
            return new Size(width, characterHeight);
        }

        private double GetCharacterHeight(SegmentDisplayStyle displayStyle) =>
            Math.Max(8d, FontSize * (displayStyle == SegmentDisplayStyle.FourteenSegment ? 0.98d : 0.92d));

        private static double GetCharacterWidth(double characterHeight, SegmentDisplayStyle displayStyle) =>
            characterHeight * (displayStyle switch
            {
                SegmentDisplayStyle.FourteenSegment => 0.72d,
                SegmentDisplayStyle.DotMatrix => 0.78d,
                _ => 0.62d
            });

        private static double ComputeTextWidth(string text, double characterWidth, double spacing, int suffixStart, double suffixScale)
        {
            if (text.Length == 0)
            {
                return characterWidth;
            }

            double width = 0d;
            for (int i = 0; i < text.Length; i++)
            {
                double scale = i >= suffixStart ? suffixScale : 1d;
                width += GetAdvance(text[i]) * characterWidth * scale;
                if (i < text.Length - 1)
                {
                    double nextScale = i + 1 >= suffixStart ? suffixScale : 1d;
                    width += spacing * Math.Min(scale, nextScale);
                }
            }

            return width;
        }

        private static int GetElectricalSuffixStart(string text, double suffixScale)
        {
            if (suffixScale >= 1d || text.Length < 2)
            {
                return text.Length;
            }

            int start = text.EndsWith("DC+AC", StringComparison.OrdinalIgnoreCase)
                ? text.Length - 5
                : text.EndsWith("DCAC", StringComparison.OrdinalIgnoreCase)
                    ? text.Length - 4
                    : text.EndsWith("DC", StringComparison.OrdinalIgnoreCase) || text.EndsWith("AC", StringComparison.OrdinalIgnoreCase)
                        ? text.Length - 2
                        : text.Length;

            if (start > 0 && start < text.Length && char.IsWhiteSpace(text[start - 1]))
            {
                start--;
            }

            return start;
        }

        private static double GetAdvance(char c) =>
            c switch
            {
                '.' => 0.26d,
                ':' => 0.34d,
                '\u00B0' => 0.72d,
                '\u00B5' or '\u03BC' => 0.92d,
                '\u25B6' => 0.65d,
                'k' => 0.72d,
                'n' or 'u' or 'v' or 'z' => 0.92d,
                'm' => 1.08d,
                '|' => 0.38d,
                ' ' => 0.48d,
                _ => 1d
            };

        private static char NormalizeCharacter(char c)
        {
            return c switch
            {
                '\u00B5' or '\u03BC' => 'u',
                '\u0192' => 'f',
                _ => c
            };
        }

        private static Segment14 ResolveFourteenSegments(char c)
        {
            if (FourteenSegmentMap.TryGetValue(c, out Segment14 exact))
            {
                return exact;
            }

            char upper = char.ToUpperInvariant(c);
            return FourteenSegmentMap.TryGetValue(upper, out Segment14 fallback) ? fallback : Segment14.None;
        }

        private static bool TryDrawSpecialSegmentCharacter(
            DrawingContext drawingContext,
            char c,
            double x,
            double y,
            double width,
            double height,
            Brush activeBrush)
        {
            switch (c)
            {
                case 'A':
                    DrawSegmentLetterA(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case 'V':
                    DrawSegmentLetterV(drawingContext, x, y, width, height, activeBrush, false);
                    return true;
                case 'v':
                    DrawSegmentLetterV(drawingContext, x, y, width, height, activeBrush, true);
                    return true;
                case 'm':
                    DrawSegmentLowerM(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case 'n':
                    DrawSegmentLowerN(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case 'u':
                    DrawSegmentLowerU(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case 'k':
                    DrawSegmentLowerK(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case 'z':
                    DrawSegmentLowerZ(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u2393':
                    DrawDcSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u223F':
                case '~':
                    DrawAcSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u03A9':
                case '\u03C9':
                    DrawOhmSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u00B0':
                    DrawDegreeSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u2225':
                    DrawParallelSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u2022':
                    DrawCenteredDot(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '\u25B6':
                    DrawDiodeSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '%':
                    DrawPercentSymbol(drawingContext, x, y, width, height, activeBrush);
                    return true;
                case '(':
                    DrawFourteenSegmentCharacter(drawingContext, x, y, width, height, Segment14.E | Segment14.F, activeBrush);
                    return true;
                case ')':
                    DrawFourteenSegmentCharacter(drawingContext, x, y, width, height, Segment14.B | Segment14.C, activeBrush);
                    return true;
                default:
                    return false;
            }
        }

        private static void DrawSegmentLetterA(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = GetLetterStrokeThickness(width);
            Point apex = new(x + (width * 0.5d), y + (height * 0.08d));
            DrawStroke(drawingContext, new Point(x + (width * 0.08d), y + (height * 0.9d)), apex, thickness, brush);
            DrawStroke(drawingContext, apex, new Point(x + (width * 0.92d), y + (height * 0.9d)), thickness, brush);
            DrawStroke(
                drawingContext,
                new Point(x + (width * 0.25d), y + (height * 0.56d)),
                new Point(x + (width * 0.75d), y + (height * 0.56d)),
                thickness,
                brush);
        }

        private static void DrawSegmentLetterV(
            DrawingContext drawingContext,
            double x,
            double y,
            double width,
            double height,
            Brush brush,
            bool lowercase)
        {
            double thickness = GetLetterStrokeThickness(width);
            double topY = y + (height * (lowercase ? 0.36d : 0.08d));
            double bottomY = y + (height * 0.9d);
            double sideInset = width * (lowercase ? 0.16d : 0.08d);
            Point vertex = new(x + (width * 0.5d), bottomY);
            DrawStroke(drawingContext, new Point(x + sideInset, topY), vertex, thickness, brush);
            DrawStroke(drawingContext, new Point(x + width - sideInset, topY), vertex, thickness, brush);
        }

        private static void DrawSegmentLowerM(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.15d, width * 0.1d);
            double top = y + (height * 0.46d);
            double bottom = y + (height * 0.87d);
            double left = x + (width * 0.12d);
            double center = x + (width * 0.5d);
            double right = x + (width * 0.88d);

            // A single top segment keeps the three stems visually connected.
            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(right, top), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(left, bottom), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(center, top), new Point(center, bottom), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(right, top), new Point(right, bottom), thickness, brush);
        }

        private static void DrawSegmentLowerN(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = GetLetterStrokeThickness(width);
            double top = y + (height * 0.34d);
            double bottom = y + (height * 0.9d);
            double left = x + (width * 0.12d);
            double right = x + (width * 0.88d);

            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(right, top), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(left, bottom), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(right, top), new Point(right, bottom), thickness, brush);
        }

        private static void DrawSegmentLowerU(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.15d, width * 0.1d);
            double top = y + (height * 0.46d);
            double lower = y + (height * 0.76d);
            double bottom = y + (height * 0.87d);
            double left = x + (width * 0.18d);
            double right = x + (width * 0.82d);
            Point bottomLeft = new(x + (width * 0.3d), bottom);
            Point bottomRight = new(x + (width * 0.7d), bottom);

            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(left, lower), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(left, lower), bottomLeft, thickness, brush);
            DrawConnectedStroke(drawingContext, bottomLeft, bottomRight, thickness, brush);
            DrawConnectedStroke(drawingContext, bottomRight, new Point(right, lower), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(right, lower), new Point(right, top), thickness, brush);
        }

        private static void DrawSegmentLowerK(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.15d, width * 0.1d);
            double top = y + (height * 0.34d);
            double upperArm = y + (height * 0.42d);
            double middle = y + (height * 0.61d);
            double bottom = y + (height * 0.87d);
            double left = x + (width * 0.2d);
            Point joint = new(x + (width * 0.34d), middle);

            DrawConnectedStroke(drawingContext, new Point(left, top), new Point(left, bottom), thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(left, middle), joint, thickness, brush);
            DrawConnectedStroke(drawingContext, joint, new Point(x + (width * 0.68d), upperArm), thickness, brush);
            DrawConnectedStroke(drawingContext, joint, new Point(x + (width * 0.68d), bottom), thickness, brush);
        }

        private static void DrawSegmentLowerZ(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = GetLetterStrokeThickness(width);
            double top = y + (height * 0.36d);
            double bottom = y + (height * 0.88d);
            double left = x + (width * 0.12d);
            double right = x + (width * 0.88d);

            DrawStroke(drawingContext, new Point(left, top), new Point(right, top), thickness, brush);
            DrawStroke(drawingContext, new Point(right, top), new Point(left, bottom), thickness, brush);
            DrawStroke(drawingContext, new Point(left, bottom), new Point(right, bottom), thickness, brush);
        }

        private static double GetLetterStrokeThickness(double width) => Math.Max(1.2d, width * 0.105d);

        private static void DrawStroke(DrawingContext drawingContext, Point start, Point end, double thickness, Brush brush)
        {
            drawingContext.DrawGeometry(brush, null, CreateDiagonalSegment(start, end, thickness));
        }

        private static void DrawConnectedStroke(DrawingContext drawingContext, Point start, Point end, double thickness, Brush brush)
        {
            var pen = new Pen(brush, thickness)
            {
                StartLineCap = PenLineCap.Square,
                EndLineCap = PenLineCap.Square
            };
            drawingContext.DrawLine(pen, start, end);
        }

        private static void DrawDcSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.2d, width * 0.10d);
            double inset = width * 0.08d;
            double lineWidth = width - (inset * 2d);
            double topY = y + (height * 0.34d);
            double bottomY = y + (height * 0.62d);

            drawingContext.DrawGeometry(brush, null, CreateHorizontalSegment(x + inset, topY, lineWidth, thickness, thickness * 0.4d));

            double dashGap = thickness * 0.75d;
            double dashWidth = (lineWidth - (dashGap * 2d)) / 3d;
            for (int i = 0; i < 3; i++)
            {
                double dashX = x + inset + (i * (dashWidth + dashGap));
                drawingContext.DrawGeometry(brush, null, CreateHorizontalSegment(dashX, bottomY, dashWidth, thickness, thickness * 0.35d));
            }
        }

        private static void DrawAcSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.2d, width * 0.10d);
            double left = x + (width * 0.08d);
            double right = x + (width * 0.92d);
            double centerY = y + (height * 0.5d);
            double amplitude = height * 0.18d;
            double step = (right - left) / 4d;
            Point[] points =
            [
                new Point(left, centerY),
                new Point(left + step, centerY - amplitude),
                new Point(left + (step * 2d), centerY),
                new Point(left + (step * 3d), centerY + amplitude),
                new Point(right, centerY)
            ];

            for (int i = 0; i < points.Length - 1; i++)
            {
                drawingContext.DrawGeometry(brush, null, CreateDiagonalSegment(points[i], points[i + 1], thickness));
            }
        }

        private static void DrawOhmSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.35d, width * 0.12d);
            double top = y + (height * 0.08d);
            double upper = y + (height * 0.27d);
            double lower = y + (height * 0.61d);
            double shoulder = y + (height * 0.78d);
            double baseline = y + (height * 0.91d);
            Point[] outline =
            [
                new Point(x + (width * 0.31d), top),
                new Point(x + (width * 0.69d), top),
                new Point(x + (width * 0.88d), upper),
                new Point(x + (width * 0.88d), lower),
                new Point(x + (width * 0.64d), shoulder),
                new Point(x + (width * 0.64d), baseline),
                new Point(x + (width * 0.94d), baseline)
            ];

            DrawConnectedStroke(drawingContext, outline[0], outline[1], thickness, brush);
            DrawConnectedStroke(drawingContext, outline[1], outline[2], thickness, brush);
            DrawConnectedStroke(drawingContext, outline[2], outline[3], thickness, brush);
            DrawConnectedStroke(drawingContext, outline[3], outline[4], thickness, brush);
            DrawConnectedStroke(drawingContext, outline[4], outline[5], thickness, brush);
            DrawConnectedStroke(drawingContext, outline[5], outline[6], thickness, brush);

            Point topLeft = new(x + (width * 0.31d), top);
            Point upperLeft = new(x + (width * 0.12d), upper);
            Point lowerLeft = new(x + (width * 0.12d), lower);
            Point shoulderLeft = new(x + (width * 0.36d), shoulder);
            Point footJoint = new(x + (width * 0.36d), baseline);
            DrawConnectedStroke(drawingContext, topLeft, upperLeft, thickness, brush);
            DrawConnectedStroke(drawingContext, upperLeft, lowerLeft, thickness, brush);
            DrawConnectedStroke(drawingContext, lowerLeft, shoulderLeft, thickness, brush);
            DrawConnectedStroke(drawingContext, shoulderLeft, footJoint, thickness, brush);
            DrawConnectedStroke(drawingContext, new Point(x + (width * 0.06d), baseline), footJoint, thickness, brush);
        }

        private static void DrawDegreeSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.1d, width * 0.09d);
            double size = Math.Min(width * 0.48d, height * 0.36d);
            double left = x + (width * 0.1d);
            double top = y + (height * 0.1d);
            Point topLeft = new(left, top);
            Point topRight = new(left + size, top);
            Point bottomLeft = new(left, top + size);
            Point bottomRight = new(left + size, top + size);

            DrawStroke(drawingContext, topLeft, topRight, thickness, brush);
            DrawStroke(drawingContext, topRight, bottomRight, thickness, brush);
            DrawStroke(drawingContext, bottomRight, bottomLeft, thickness, brush);
            DrawStroke(drawingContext, bottomLeft, topLeft, thickness, brush);
        }

        private static void DrawParallelSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double thickness = Math.Max(1.2d, width * 0.11d);
            double segmentHeight = height * 0.74d;
            double top = y + ((height - segmentHeight) / 2d);
            drawingContext.DrawGeometry(brush, null, CreateVerticalSegment(x + (width * 0.32d), top, thickness, segmentHeight, thickness * 0.35d));
            drawingContext.DrawGeometry(brush, null, CreateVerticalSegment(x + (width * 0.64d), top, thickness, segmentHeight, thickness * 0.35d));
        }

        private static void DrawCenteredDot(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double size = Math.Max(2d, width * 0.24d);
            drawingContext.DrawRoundedRectangle(
                brush,
                null,
                new Rect(x + ((width - size) / 2d), y + ((height - size) / 2d), size, size),
                size * 0.25d,
                size * 0.25d);
        }

        private static void DrawDiodeSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double centerY = y + (height * 0.5d);
            var triangle = new StreamGeometry();
            using (StreamGeometryContext context = triangle.Open())
            {
                context.BeginFigure(new Point(x + (width * 0.14d), y + (height * 0.2d)), true, true);
                context.LineTo(new Point(x + (width * 0.68d), centerY), true, false);
                context.LineTo(new Point(x + (width * 0.14d), y + (height * 0.8d)), true, false);
            }

            triangle.Freeze();
            drawingContext.DrawGeometry(brush, null, triangle);
        }

        private static void DrawPercentSymbol(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double dotSize = Math.Max(2d, width * 0.20d);
            double radius = dotSize * 0.25d;
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x + (width * 0.08d), y + (height * 0.12d), dotSize, dotSize), radius, radius);
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x + width - dotSize - (width * 0.08d), y + height - dotSize - (height * 0.12d), dotSize, dotSize), radius, radius);
            drawingContext.DrawGeometry(
                brush,
                null,
                CreateDiagonalSegment(
                    new Point(x + (width * 0.78d), y + (height * 0.12d)),
                    new Point(x + (width * 0.22d), y + (height * 0.88d)),
                    Math.Max(1.2d, width * 0.09d)));
        }

        private static void DrawDotMatrixCharacter(
            DrawingContext drawingContext,
            double x,
            double y,
            double width,
            double height,
            IReadOnlyList<string> glyph,
            Brush activeBrush)
        {
            const int columns = 5;
            const int rows = 7;

            double cellWidth = width / columns;
            double cellHeight = height / rows;
            double dotSize = Math.Min(cellWidth, cellHeight) * 0.72d;
            double radius = dotSize * 0.18d;
            double offsetX = (cellWidth - dotSize) / 2d;
            double offsetY = (cellHeight - dotSize) / 2d;

            for (int row = 0; row < rows; row++)
            {
                string pattern = glyph[row];
                for (int column = 0; column < columns; column++)
                {
                    if (pattern[column] != '1')
                    {
                        continue;
                    }

                    drawingContext.DrawRoundedRectangle(
                        activeBrush,
                        null,
                        new Rect(
                            x + (column * cellWidth) + offsetX,
                            y + (row * cellHeight) + offsetY,
                            dotSize,
                            dotSize),
                        radius,
                        radius);
                }
            }
        }

        private static void DrawSevenSegmentCharacter(
            DrawingContext drawingContext,
            double x,
            double y,
            double width,
            double height,
            Segment7 litSegments,
            Brush activeBrush,
            FontWeight fontWeight)
        {
            bool isBold = fontWeight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight();
            double thickness = Math.Max(isBold ? 1.65d : 1.35d, width * (isBold ? 0.18d : 0.13d));
            double slant = thickness * 0.48d;
            double halfHeight = height / 2d;
            double inset = thickness * 0.72d;
            double horizontalLength = Math.Max(thickness, width - (inset * 2d));
            double verticalHeight = Math.Max(thickness, halfHeight - (thickness * 1.2d));

            var segments = new Dictionary<Segment7, Geometry>
            {
                [Segment7.A] = CreateHorizontalSegment(x + inset, y, horizontalLength, thickness, slant),
                [Segment7.G] = CreateHorizontalSegment(x + inset, y + halfHeight - (thickness / 2d), horizontalLength, thickness, slant),
                [Segment7.D] = CreateHorizontalSegment(x + inset, y + height - thickness, horizontalLength, thickness, slant),
                [Segment7.F] = CreateVerticalSegment(x, y + (thickness * 0.55d), thickness, verticalHeight, slant),
                [Segment7.B] = CreateVerticalSegment(x + width - thickness, y + (thickness * 0.55d), thickness, verticalHeight, slant),
                [Segment7.E] = CreateVerticalSegment(x, y + halfHeight + (thickness * 0.18d), thickness, verticalHeight, slant),
                [Segment7.C] = CreateVerticalSegment(x + width - thickness, y + halfHeight + (thickness * 0.18d), thickness, verticalHeight, slant)
            };

            // Anchor the shear at the baseline so digits lean right without moving their feet.
            drawingContext.PushTransform(new SkewTransform(-6d, 0d, x + (width / 2d), y + height));
            try
            {
                foreach ((Segment7 key, Geometry geometry) in segments)
                {
                    if (litSegments.HasFlag(key))
                    {
                        drawingContext.DrawGeometry(activeBrush, null, geometry);
                    }
                }
            }
            finally
            {
                drawingContext.Pop();
            }
        }

        private static void DrawFourteenSegmentCharacter(
            DrawingContext drawingContext,
            double x,
            double y,
            double width,
            double height,
            Segment14 litSegments,
            Brush activeBrush)
        {
            double thickness = Math.Max(1.2d, width * 0.11d);
            double slant = thickness * 0.42d;
            double halfHeight = height / 2d;
            double inset = thickness * 0.72d;
            double horizontalLength = Math.Max(thickness, width - (inset * 2d));
            double verticalHeight = Math.Max(thickness, halfHeight - (thickness * 1.4d));
            double diagTopY = y + (thickness * 0.55d);
            double diagBottomY = y + height - (thickness * 0.55d);
            double centerX = x + ((width - thickness) / 2d);

            var segments = new Dictionary<Segment14, Geometry>
            {
                [Segment14.A] = CreateHorizontalSegment(x + inset, y, horizontalLength, thickness, slant),
                [Segment14.D] = CreateHorizontalSegment(x + inset, y + height - thickness, horizontalLength, thickness, slant),
                [Segment14.G1] = CreateHorizontalSegment(x + inset, y + halfHeight - (thickness / 2d), (horizontalLength / 2d) - (thickness * 0.15d), thickness, slant),
                [Segment14.G2] = CreateHorizontalSegment(x + inset + (horizontalLength / 2d) + (thickness * 0.15d), y + halfHeight - (thickness / 2d), (horizontalLength / 2d) - (thickness * 0.15d), thickness, slant),
                [Segment14.F] = CreateVerticalSegment(x, y + (thickness * 0.55d), thickness, verticalHeight, slant),
                [Segment14.B] = CreateVerticalSegment(x + width - thickness, y + (thickness * 0.55d), thickness, verticalHeight, slant),
                [Segment14.E] = CreateVerticalSegment(x, y + halfHeight + (thickness * 0.18d), thickness, verticalHeight, slant),
                [Segment14.C] = CreateVerticalSegment(x + width - thickness, y + halfHeight + (thickness * 0.18d), thickness, verticalHeight, slant),
                [Segment14.H] = CreateDiagonalSegment(new Point(x + inset, diagTopY), new Point(centerX + (thickness * 0.5d), y + halfHeight - thickness), thickness),
                [Segment14.I] = CreateVerticalSegment(centerX, y + (thickness * 0.7d), thickness, verticalHeight, slant * 0.7d),
                [Segment14.J] = CreateDiagonalSegment(new Point(x + width - inset, diagTopY), new Point(centerX + (thickness * 0.5d), y + halfHeight - thickness), thickness),
                [Segment14.K] = CreateDiagonalSegment(new Point(x + inset, diagBottomY), new Point(centerX + (thickness * 0.5d), y + halfHeight + thickness), thickness),
                [Segment14.L] = CreateVerticalSegment(centerX, y + halfHeight + (thickness * 0.18d), thickness, verticalHeight, slant * 0.7d),
                [Segment14.M] = CreateDiagonalSegment(new Point(x + width - inset, diagBottomY), new Point(centerX + (thickness * 0.5d), y + halfHeight + thickness), thickness)
            };

            foreach ((Segment14 key, Geometry geometry) in segments)
            {
                if (litSegments.HasFlag(key))
                {
                    drawingContext.DrawGeometry(activeBrush, null, geometry);
                }
            }
        }

        private static Geometry CreateHorizontalSegment(double x, double y, double width, double height, double slant)
        {
            double midY = y + (height / 2d);
            var geometry = new StreamGeometry();

            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(new Point(x + slant, y), true, true);
                context.LineTo(new Point(x + width - slant, y), true, false);
                context.LineTo(new Point(x + width, midY), true, false);
                context.LineTo(new Point(x + width - slant, y + height), true, false);
                context.LineTo(new Point(x + slant, y + height), true, false);
                context.LineTo(new Point(x, midY), true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        private static Geometry CreateVerticalSegment(double x, double y, double width, double height, double slant)
        {
            double midX = x + (width / 2d);
            var geometry = new StreamGeometry();

            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(new Point(x, y + slant), true, true);
                context.LineTo(new Point(midX, y), true, false);
                context.LineTo(new Point(x + width, y + slant), true, false);
                context.LineTo(new Point(x + width, y + height - slant), true, false);
                context.LineTo(new Point(midX, y + height), true, false);
                context.LineTo(new Point(x, y + height - slant), true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        private static Geometry CreateDiagonalSegment(Point start, Point end, double thickness)
        {
            Vector direction = end - start;
            if (direction.LengthSquared < double.Epsilon)
            {
                return Geometry.Empty;
            }

            direction.Normalize();
            Vector normal = new(-direction.Y, direction.X);
            Vector halfNormal = normal * (thickness / 2d);
            Vector cap = direction * (thickness * 0.55d);

            Point p1 = start + cap + halfNormal;
            Point p2 = end - cap + halfNormal;
            Point p3 = end - cap - halfNormal;
            Point p4 = start + cap - halfNormal;

            var geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(p1, true, true);
                context.LineTo(p2, true, false);
                context.LineTo(p3, true, false);
                context.LineTo(p4, true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        private static void DrawDot(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double size = Math.Max(2d, width * 0.24d);
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x, y + height - size, size, size), size / 3d, size / 3d);
        }

        private static void DrawColon(DrawingContext drawingContext, double x, double y, double width, double height, Brush brush)
        {
            double size = Math.Max(2d, width * 0.22d);
            double topY = y + (height * 0.3d);
            double bottomY = y + (height * 0.68d);

            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x, topY, size, size), size / 3d, size / 3d);
            drawingContext.DrawRoundedRectangle(brush, null, new Rect(x, bottomY, size, size), size / 3d, size / 3d);
        }
    }
}
