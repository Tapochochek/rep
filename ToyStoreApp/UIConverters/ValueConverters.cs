using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ToyStoreApp.Domain;

namespace ToyStoreApp.UIConverters
{
    
    public class ProductRowBackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not Product p) return Brushes.White;
            if (p.Discount > 17)
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFDEAD")!);
            return Brushes.White;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    
    public class PhotoPathConverter : IValueConverter
    {
        private static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;

        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? raw = value as string;
            string fullPath = ResolveImagePath(raw);

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption  = BitmapCacheOption.OnLoad;
                bmp.UriSource    = new Uri(fullPath, UriKind.Absolute);
                bmp.EndInit();
                return bmp;
            }
            catch { return null; }
        }

       
        private static string ResolveImagePath(string? rawPath)
        {
            if (!string.IsNullOrWhiteSpace(rawPath))
            {
                if (Path.IsPathRooted(rawPath) && File.Exists(rawPath))
                    return rawPath;

                string fileName    = Path.GetFileName(rawPath);
                string inResources = Path.Combine(BaseDir, "Resources", fileName);
                if (File.Exists(inResources)) return inResources;

                string direct = Path.Combine(BaseDir, rawPath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(direct)) return direct;
            }

            
            return Path.Combine(BaseDir, "Resources", "picture.png");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

   
    public class HasDiscountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool hasDiscount = value is int i && i > 0;
            bool invert      = parameter as string == "invert";
            bool show        = invert ? !hasDiscount : hasDiscount;
            return show ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class PriceFormatConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                double d  => $"{d:F2} руб.",
                float f   => $"{f:F2} руб.",
                decimal m => $"{m:F2} руб.",
                _         => value?.ToString() ?? ""
            };
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
