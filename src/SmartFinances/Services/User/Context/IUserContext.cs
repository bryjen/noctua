namespace SmartFinances.Services.User.Context;

public interface IUserContext
{
    Task<Guid> GetCurrentUserIdAsync();
}
