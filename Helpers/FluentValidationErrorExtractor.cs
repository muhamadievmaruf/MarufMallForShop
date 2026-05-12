using System.Text.RegularExpressions;

namespace MarufMallForShop.Helpers
{
    public class FluentValidationErrorExtractor
    {
        public static string ExtractErrorMessage(string input)
        {
            string pattern = @": (.*?) Severity";

            Match match = Regex.Match(input, pattern, RegexOptions.Singleline);

            if (match.Success)
            {
                return match.Groups[1].Value.Trim();
            }

            return string.Empty;
        }
    }
}
