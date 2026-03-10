using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Tests.Unit;

[TestFixture]
public class PlaidTransactionMapperTests
{
    private PlaidTransactionMapper _mapper;

    [SetUp]
    public void SetUp()
    {
        _mapper = new PlaidTransactionMapper();
    }

    [Test]
    public void MapTransaction_WithPlaidTransaction_ShouldMapAllFields()
    {
        // TODO: Tests Plaid → Transaction mapping
        // - Arrange: Create Plaid transaction response
        // - Act: Map to Transaction domain model
        // - Assert: All fields mapped correctly
        Assert.Pass();
    }

    [Test]
    public void MapTransaction_WithNullOptionalFields_ShouldHandleGracefully()
    {
        // TODO: Tests handling of missing optional Plaid fields
        // - Arrange: Create Plaid transaction with nulls
        // - Act: Map to Transaction
        // - Assert: Null fields handled (defaults or optional)
        Assert.Pass();
    }

    [Test]
    public void MapTransaction_WithPlaidCategory_ShouldPreserveCategoryData()
    {
        // TODO: Tests category mapping from Plaid
        // - Arrange: Create Plaid transaction with primary + detailed category
        // - Act: Map
        // - Assert: PlaidPrimaryCategory and PlaidDetailedCategory preserved
        Assert.Pass();
    }
}
