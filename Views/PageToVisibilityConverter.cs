using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace Курсовой_проект.Views
{
    public class PageToVisibilityConverter : IValueConverter
    {
        // Преобразует значение из ViewModel в Visibility.
        // value — текущая страница, parameter — имя страницы из XAML
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value?.ToString() == parameter?.ToString() ? Visibility.Visible : Visibility.Collapsed;

        // Обратное преобразование не нужно.
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
