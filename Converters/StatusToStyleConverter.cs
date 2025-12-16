using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;

namespace DDTank.Converters
{
	public class StatusToStyleConverter : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
		{
			if (value is Enums.Status status)
			{
				if (status == Enums.Status.Running)
					return Application.Current.Resources["ButtonDanger"] as Style;
			}
			return Application.Current.Resources["ButtonSuccess"] as Style ;
		}

		public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
		{
			throw new NotImplementedException();
		}
	}
}
