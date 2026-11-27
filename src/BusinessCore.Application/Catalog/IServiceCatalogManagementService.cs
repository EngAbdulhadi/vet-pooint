namespace BusinessCore.Application.Catalog;

public abstract record ServiceChange
{
    // Omit Id to create a new record. A supplied Id must identify an active record.
    public sealed record Save(string Name, int DurationMinutes, decimal Price, Guid? Id = null) : ServiceChange;
    public sealed record Archive(Guid Id) : ServiceChange;
}

public interface IServiceCatalogManagementService
{
    // The calling adapter derives the actor from the authenticated principal.
    Task<CatalogResult> ApplyAsync(ServiceChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<ServiceReadResult> GetAsync(Guid id, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<ServiceReadResult> ListAsync(int page, int pageSize, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
}

public sealed record ServiceRecord(Guid Id, string Name, int DurationMinutes, decimal Price, string Currency);

public abstract record ServiceReadResult
{
    public sealed record Found(ServiceRecord Service) : ServiceReadResult;
    public sealed record Listed(IReadOnlyList<ServiceRecord> Services, int Total) : ServiceReadResult;
    public sealed record Failed(CatalogFailure Reason) : ServiceReadResult;
}
