namespace GreenCharge.API.ErrorHandling;

public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
    public virtual int StatusCode => StatusCodes.Status400BadRequest;
}
