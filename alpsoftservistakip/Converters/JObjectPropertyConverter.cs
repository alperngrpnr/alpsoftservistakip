using System;
using System.Globalization;
using System.Windows.Data;
using Newtonsoft.Json.Linq;

namespace alpsoftservistakip.Converters
{
    /// <summary>
    /// JObject'in dinamik property'lerine binding yapmak için converter
    /// </summary>
    public class JObjectPropertyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
                return null;

            string propertyName = parameter.ToString();

            // 1. JObject desteği
            if (value is JObject jObject)
            {
                var token = jObject.GetValue(propertyName, StringComparison.OrdinalIgnoreCase);
                if (token == null)
                    return null;

                try
                {
                    if (targetType == typeof(string) && token.Type == JTokenType.Date)
                    {
                        var dateValue = (DateTime?)token;
                        if (dateValue.HasValue)
                        {
                            return dateValue.Value.ToString("dd.MM.yyyy HH:mm");
                        }
                    }

                    return token.ToObject<object>();
                }
                catch
                {
                    return null;
                }
            }

            // 2. POCO / DTO nesne desteği (Reflection)
            try
            {
                var prop = value.GetType().GetProperty(propertyName, 
                    System.Reflection.BindingFlags.Public | 
                    System.Reflection.BindingFlags.Instance | 
                    System.Reflection.BindingFlags.IgnoreCase);

                if (prop != null)
                {
                    var val = prop.GetValue(value);
                    if (val is DateTime dt && targetType == typeof(string))
                    {
                        return dt.ToString("dd.MM.yyyy HH:mm");
                    }
                    return val;
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
