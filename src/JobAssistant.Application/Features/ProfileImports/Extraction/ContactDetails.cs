using System.Text.RegularExpressions;

namespace JobAssistant.Application.Features.ProfileImports.Extraction;

/// <summary>
/// Finds the email address and phone number in a document and takes them out, so the model never sees them.
/// </summary>
internal sealed partial record ContactDetails(string? Email, string? Phone, string RemainingText)
{
    public static ContactDetails Extract(string text)
    {
        var email = EmailRegex().Match(text);
        var withoutEmail = EmailRegex().Replace(text, " ");
        var phones = PhoneRegex().Matches(withoutEmail).Select(x => x.Value).Where(IsPhone).ToList();
        var remaining = PhoneRegex().Replace(withoutEmail, x => IsPhone(x.Value) ? " " : x.Value);

        return new ContactDetails(email.Success ? email.Value : null, phones.FirstOrDefault()?.Trim(), remaining);
    }

    private static bool IsPhone(string value)
    {
        var digits = value.Count(char.IsAsciiDigit);
        // A period such as "01/2015 - 12/2019" looks a lot like a phone number.
        return digits is >= 8 and <= 15 && (value.StartsWith('+') || !YearRegex().IsMatch(value));
    }

    [GeneratedRegex(@"[\w.+\-]+@[\w\-]+(\.[\w\-]+)+")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?<![\w/.])(\+|\(|\d)[\d ().\-/]{6,30}\d(?!\w)")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"(?<!\d)(19|20)\d\d(?!\d)")]
    private static partial Regex YearRegex();
}
