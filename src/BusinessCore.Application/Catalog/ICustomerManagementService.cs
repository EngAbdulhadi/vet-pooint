namespace BusinessCore.Application.Catalog;

public abstract record CustomerChange
{
    // Omit Id to create a new record. A supplied Id must identify an active record.
    public sealed record Save(string DisplayName, string? Email = null, string? Phone = null, Guid? Id = null) : CustomerChange;
    public sealed record Archive(Guid Id) : CustomerChange;
}

public interface ICustomerManagementService
{
    // The calling adapter derives the actor from the authenticated principal.
    Task<CatalogResult> ApplyAsync(CustomerChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReadResult> GetAsync(Guid id, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<CustomerReadResult> ListAsync(int page, int pageSize, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
}

public sealed record CustomerRecord(Guid Id, string DisplayName, string? Email, string? Phone);

public abstract record CustomerReadResult
{
    public sealed record Found(CustomerRecord Customer) : CustomerReadResult;
    public sealed record Listed(IReadOnlyList<CustomerRecord> Customers, int Total) : CustomerReadResult;
    public sealed record Failed(CatalogFailure Reason) : CustomerReadResult;
}
