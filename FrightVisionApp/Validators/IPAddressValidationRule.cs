using System.Globalization;
using System.Net;
using System.Windows.Controls;

namespace FrightVision.App.Validators
{
    public class IPAddressValidationRule : ValidationRule
    {
        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            return IPAddress.TryParse(value.ToString(), out _)
                ? ValidationResult.ValidResult
                : new ValidationResult(false, errorContent: null);
        }
    }
}
