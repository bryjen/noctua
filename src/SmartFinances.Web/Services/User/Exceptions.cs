namespace SmartFinances.Web.Services.User;

/// <summary>
/// Thrown when a resource conflict occurs (e.g., duplicate email)
/// </summary>
public class ConflictException(string message) : Exception(message);

/// <summary>
/// Thrown when a resource is not found
/// </summary>
public class NotFoundException(string message) : Exception(message);
