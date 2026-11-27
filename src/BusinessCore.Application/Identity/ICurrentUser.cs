namespace BusinessCore.Application.Identity;

public interface ICurrentUser
{
    Guid? UserId { get; }
}
