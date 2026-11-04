namespace GameBackend.Application.Exceptions;

public sealed class AccountPendingDeletionException : Exception
{
    public AccountPendingDeletionException() : base("Account is deactivated and can be restored.") { }
}
