namespace BusinessCore.Application.Catalog;

public abstract record StaffChange
{
    // Omit Id to create a new record. A supplied Id must identify an active record.
    public sealed record Save(string DisplayName, Guid? Id = null) : StaffChange;
    public sealed record Archive(Guid Id) : StaffChange;
}

public interface IStaffManagementService
{
    // The calling adapter derives the actor from the authenticated principal.
    Task<CatalogResult> ApplyAsync(StaffChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<StaffReadResult> GetAsync(Guid id, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<StaffReadResult> ListAsync(int page, int pageSize, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
}

public sealed record StaffRecord(Guid Id, string DisplayName);

public abstract record StaffReadResult
{
    public sealed record Found(StaffRecord Staff) : StaffReadResult;
    public sealed record Listed(IReadOnlyList<StaffRecord> Staff, int Total) : StaffReadResult;
    public sealed record Failed(CatalogFailure Reason) : StaffReadResult;
}
