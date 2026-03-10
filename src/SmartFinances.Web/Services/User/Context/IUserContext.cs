namespace SmartFinances.Web.Services.User.Context;

public interface IUserContext
{
    Task<Guid> GetCurrentUserIdAsync();
}
