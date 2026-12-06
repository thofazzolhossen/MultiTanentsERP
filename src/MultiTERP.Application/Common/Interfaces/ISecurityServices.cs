namespace MultiTERP.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
