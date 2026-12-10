namespace MultiTenant.Application.Validation;

public sealed class TenantOwnershipException : Exception
{
    public TenantOwnershipException(string message) : base(message)
    {
    }
}

public sealed class MissingTenantContextException : Exception
{
    public MissingTenantContextException(string message = "Trusted tenant context is not established. Fail closed.")
        : base(message)
    {
    }
}
