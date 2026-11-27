namespace BusinessCore.Application.Catalog;

public enum AssignmentOperation { Assign, Disable, Reactivate }

public sealed record AssignmentChange(Guid StaffId, Guid ServiceId, AssignmentOperation Operation);

public interface IStaffServiceManagementService
{
    // The calling adapter derives the actor from the authenticated principal.
    Task<CatalogResult> ApplyAsync(AssignmentChange change, Guid authenticatedActorUserId, CancellationToken cancellationToken = default);
    Task<AssignmentReadResult> ListAsync(Guid staffId, int page, int pageSize, Guid authenticatedActorUserId,
        CancellationToken cancellationToken = default);
}

public sealed record AssignmentRecord(Guid StaffId, Guid ServiceId, string ServiceName, DateTime? DisabledAt);

public abstract record AssignmentReadResult
{
    public sealed record Listed(IReadOnlyList<AssignmentRecord> Assignments, int Total) : AssignmentReadResult;
    public sealed record Failed(CatalogFailure Reason) : AssignmentReadResult;
}
