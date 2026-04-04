using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;

namespace DMM_Line
{
    public partial class SplashScreenWindow : Window
    {
        public SplashScreenWindow()
        {
            InitializeComponent();
            DataContext = CreateViewModel();
        }

        private static SplashScreenViewModel CreateViewModel()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

            return isDark
                ? new SplashScreenViewModel(
                    "pack://application:,,,/DMM-Line;component/Assets/Images/Logo_DaVinci_Completo_Dark.png",
                    "#FF10141D",
                    "#FF2E3749",
                    "#FFE8ECF4",
                    "#B8E8ECF4",
                    "#FF7AA2FF",
                    "#FF233047")
                : new SplashScreenViewModel(
                    "pack://application:,,,/DMM-Line;component/Assets/Images/Logo_DaVinci_Completo.png",
                    "#FFF3F6FB",
                    "#FFD9D9D9",
                    "#FF1A237E",
                    "#AA000000",
                    "#FF1A237E",
                    "#FFE1E7F0");
        }

        private sealed class SplashScreenViewModel
        {
            public SplashScreenViewModel(
                string logoUri,
                string background,
                string border,
                string primaryForeground,
                string secondaryForeground,
                string accent,
                string progressTrack)
            {
                SplashLogoSource = LoadTrimmedBitmap(logoUri);
                SplashBackgroundBrush = CreateBrush(background);
                SplashBorderBrush = CreateBrush(border);
                SplashPrimaryForegroundBrush = CreateBrush(primaryForeground);
                SplashSecondaryForegroundBrush = CreateBrush(secondaryForeground);
                SplashAccentBrush = CreateBrush(accent);
                SplashProgressTrackBrush = CreateBrush(progressTrack);
            }

            public ImageSource SplashLogoSource { get; }

            public Brush SplashBackgroundBrush { get; }

            public Brush SplashBorderBrush { get; }

            public Brush SplashPrimaryForegroundBrush { get; }

            public Brush SplashSecondaryForegroundBrush { get; }

            public Brush SplashAccentBrush { get; }

            public Brush SplashProgressTrackBrush { get; }

            private static SolidColorBrush CreateBrush(string hex) =>
                new((Color)ColorConverter.ConvertFromString(hex));

            private static ImageSource LoadTrimmedBitmap(string logoUri)
            {
                BitmapImage source = new();
                source.BeginInit();
                source.UriSource = new Uri(logoUri, UriKind.Absolute);
                source.CacheOption = BitmapCacheOption.OnLoad;
                source.EndInit();
                source.Freeze();

                FormatConvertedBitmap converted = new(source, PixelFormats.Bgra32, null, 0);
                converted.Freeze();

                int stride = converted.PixelWidth * 4;
                byte[] pixels = new byte[converted.PixelHeight * stride];
                converted.CopyPixels(pixels, stride, 0);

                int left = converted.PixelWidth;
                int top = converted.PixelHeight;
                int right = -1;
                int bottom = -1;

                for (int y = 0; y < converted.PixelHeight; y++)
                {
                    for (int x = 0; x < converted.PixelWidth; x++)
                    {
                        int alpha = pixels[(y * stride) + (x * 4) + 3];

                        if (alpha <= 8)
                        {
                            continue;
                        }

                        if (x < left)
                        {
                            left = x;
                        }

                        if (x > right)
                        {
                            right = x;
                        }

                        if (y < top)
                        {
                            top = y;
                        }

                        if (y > bottom)
                        {
                            bottom = y;
                        }
                    }
                }

                if (right < left || bottom < top)
                {
                    return source;
                }

                CroppedBitmap cropped = new(
                    source,
                    new Int32Rect(left, top, right - left + 1, bottom - top + 1));
                cropped.Freeze();
                return cropped;
            }
        }
    }
}
