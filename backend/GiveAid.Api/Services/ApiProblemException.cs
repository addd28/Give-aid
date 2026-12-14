namespace GiveAid.Api.Services;

public sealed class ApiProblemException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}
