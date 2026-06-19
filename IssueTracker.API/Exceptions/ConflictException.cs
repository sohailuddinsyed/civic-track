namespace IssueTracker.API.Exceptions;

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
