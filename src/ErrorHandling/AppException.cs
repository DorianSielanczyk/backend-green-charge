namespace GreenCharge.API.ErrorHandling;

public abstract class AppException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = code;

    public virtual int StatusCode => StatusCodes.Status400BadRequest;
}
