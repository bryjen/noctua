namespace SmartFinances.Web.Services;

public interface ICurrentUserService
{
    Task<int> GetCurrentUserIdAsync();
}
