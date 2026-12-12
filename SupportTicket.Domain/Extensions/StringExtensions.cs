using SupportTicket.Domain.Exceptions;

namespace SupportTicket.Domain.Extensions;

public static class StringExtensions
{
    public static string Capitalize(this string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Cannot capitalize an empty word.", nameof(value));
        }
        value = value.Trim();
        char firstLetter = char.ToUpper(value[0]);
        if (value.Length == 1)
        {
            return firstLetter.ToString();
        }
        string rest = value[1..].ToLower();
        return firstLetter + rest;
    }

    public static void ThrowIfEmptyOrWhiteSpace(this string value, string nameOfField)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new EmptyOrWhiteSpaceException(nameOfField);
        }
    }
}
