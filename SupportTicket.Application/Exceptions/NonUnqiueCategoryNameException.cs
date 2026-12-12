namespace SupportTicket.Application.Exceptions;

public class NonUnqiueCategoryNameException(string name) : Exception($"'{name} as a category name is used already in another category.")
{
}
