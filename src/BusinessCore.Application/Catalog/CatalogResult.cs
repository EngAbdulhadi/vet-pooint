namespace BusinessCore.Application.Catalog;

public enum CatalogFailure
{
    BusinessNotConfigured, BusinessUnavailable, Forbidden, InvalidInput, NotFound, Archived,
    OutstandingAppointments, DuplicateServiceName, AssignmentAlreadyActive, AssignmentAlreadyDisabled, StorageFailure
}

public abstract record CatalogResult
{
    public sealed record Saved(Guid Id) : CatalogResult;
    public sealed record AssignmentSaved(Guid StaffId, Guid ServiceId) : CatalogResult;
    public sealed record Failed(CatalogFailure Reason) : CatalogResult;
}
