using Microsoft.Extensions.Logging.Abstractions;
using SmartFinances.Web.Services.User;
using SmartFinances.Web.Services.User.Auth;

namespace SmartFinances.Web.Tests.Unit;

[TestFixture]
public class PasswordValidatorTests
{
    private PasswordValidator _validator;

    [SetUp]
    public void SetUp()
    {
        _validator = new PasswordValidator(NullLogger<PasswordValidator>.Instance);
    }

    [Test]
    public void ValidatePassword_WithStrongPassword_ShouldBeValid()
    {
        // TODO: Tests password strength validation
        // - Arrange: Create strong password (length, complexity)
        // - Act: Validate
        // - Assert: Returns valid
        Assert.Pass();
    }

    [Test]
    public void ValidatePassword_WithWeakPassword_ShouldFail()
    {
        // TODO: Tests rejection of weak passwords
        // - Arrange: Create weak password (too short, no special chars, etc)
        // - Act: Validate
        // - Assert: Returns invalid with reason
        Assert.Pass();
    }

    [Test]
    public void ValidatePassword_WithCommonPassword_ShouldReject()
    {
        // TODO: Tests rejection of common/dictionary passwords
        // - Arrange: Use password like "password123"
        // - Act: Validate
        // - Assert: Returns invalid
        Assert.Pass();
    }
}
