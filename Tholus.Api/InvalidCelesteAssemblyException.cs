namespace Tholus.Api;

/// <summary>
///   An attempt was made to load a Celeste assembly that is not valid.
/// </summary>
public class InvalidCelesteAssemblyException : Exception
{
    public InvalidCelesteAssemblyException() : base("An attempt was made to load a Celeste assembly that is not valid.")
    {
    }

    public InvalidCelesteAssemblyException(string? message) : base(message)
    {
    }

    public InvalidCelesteAssemblyException(string? message, Exception? innerException) : base(message, innerException)
    {
    }
}
