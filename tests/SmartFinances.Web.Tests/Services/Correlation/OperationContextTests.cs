using NUnit.Framework;
using SmartFinances.Services.Correlation;

namespace SmartFinances.Tests.Services.Correlation;

[TestFixture]
public class OperationContextTests
{
    [Test]
    public void CircuitId_IsStableAndEightCharacters()
    {
        // Arrange
        var opCtx = new OperationContext();
        var circuitId1 = opCtx.CircuitId;
        var circuitId2 = opCtx.CircuitId;

        // Act & Assert
        Assert.That(circuitId1, Is.EqualTo(circuitId2), "CircuitId should be stable");
        Assert.That(circuitId1.Length, Is.EqualTo(8), "CircuitId should be 8 characters");
        Assert.That(circuitId1, Does.Match("^[a-f0-9]{8}$"), "CircuitId should be hexadecimal");
    }

    [Test]
    public void CircuitId_PersistsAcrossInstancesInSameContext()
    {
        // Arrange
        var opCtx1 = new OperationContext();
        var id1 = opCtx1.CircuitId;

        // Act
        var opCtx2 = new OperationContext();
        var id2 = opCtx2.CircuitId;

        // Assert
        // With AsyncLocal, both instances share the same CircuitId within the same async context
        Assert.That(id1, Is.EqualTo(id2), "Same async context should share CircuitId");
    }

    [Test]
    public void OperationStack_IsNullWhenEmpty()
    {
        // Arrange
        var opCtx = new OperationContext();

        // Act & Assert
        Assert.That(opCtx.OperationStack, Is.Null, "OperationStack should be null when no operations are active");
    }

    [Test]
    public void BeginOperation_ReturnsDisposableAndPopulatesStack()
    {
        // Arrange
        var opCtx = new OperationContext();

        // Act
        using var op = opCtx.BeginOperation("TestOperation");

        // Assert
        Assert.That(opCtx.OperationStack, Is.Not.Null, "OperationStack should not be null during operation");
        Assert.That(opCtx.OperationStack, Does.Contain("TestOperation"), "OperationStack should contain operation name");
    }

    [Test]
    public void BeginOperation_AssignsUniqueIds()
    {
        // Arrange
        var opCtx = new OperationContext();
        using var op1 = opCtx.BeginOperation("Op1");
        var stack1 = opCtx.OperationStack;

        opCtx = new OperationContext();
        using var op2 = opCtx.BeginOperation("Op1");
        var stack2 = opCtx.OperationStack;

        // Act & Assert
        Assert.That(stack1, Is.Not.EqualTo(stack2), "Different operations should have different IDs");
    }

    [Test]
    public void Nesting_DisplaysCorrectStack()
    {
        // Arrange
        var opCtx = new OperationContext();

        // Act
        using var op1 = opCtx.BeginOperation("Operation1");
        var stack1 = opCtx.OperationStack;

        using var op2 = opCtx.BeginOperation("Operation2");
        var stack2 = opCtx.OperationStack;

        using var op3 = opCtx.BeginOperation("Operation3");
        var stack3 = opCtx.OperationStack;

        // Assert
        Assert.That(stack2, Does.Match(@"^\w{8},Operation1 > \w{8},Operation2$"), "Two operations should display as 'id1,Op1 > id2,Op2'");
        Assert.That(stack3, Does.Match(@"^\w{8},Operation1 > \w{8},Operation2 > \w{8},Operation3$"), "Three operations should display in correct order");
    }

    [Test]
    public void Nesting_PopsCorrectlyOnDispose()
    {
        // Arrange
        var opCtx = new OperationContext();
        using (var op1 = opCtx.BeginOperation("Op1"))
        {
            using (var op2 = opCtx.BeginOperation("Op2"))
            {
                using (var op3 = opCtx.BeginOperation("Op3"))
                {
                    // Inside Op3
                    Assert.That(opCtx.OperationStack, Does.Contain("Op1"));
                    Assert.That(opCtx.OperationStack, Does.Contain("Op2"));
                    Assert.That(opCtx.OperationStack, Does.Contain("Op3"));
                }

                // Op3 should be popped
                Assert.That(opCtx.OperationStack, Does.Not.Contain("Op3"));
                Assert.That(opCtx.OperationStack, Does.Contain("Op1"));
                Assert.That(opCtx.OperationStack, Does.Contain("Op2"));
            }

            // Op2 should be popped
            Assert.That(opCtx.OperationStack, Does.Not.Contain("Op2"));
            Assert.That(opCtx.OperationStack, Does.Contain("Op1"));
        }

        // Op1 should be popped, stack should be null
        Assert.That(opCtx.OperationStack, Is.Null, "Stack should be null after all operations are disposed");
    }

    [Test]
    public void Dispose_IsIdempotent()
    {
        // Arrange
        var opCtx = new OperationContext();
        var op = opCtx.BeginOperation("TestOp");

        // Act
        op.Dispose();
        var stack1 = opCtx.OperationStack;

        op.Dispose();  // Second dispose
        var stack2 = opCtx.OperationStack;

        // Assert
        Assert.That(stack1, Is.Null);
        Assert.That(stack2, Is.Null, "Multiple disposes should not cause errors");
    }

    [Test]
    public void OperationStack_FormatsCorrelyWithIdsAndNames()
    {
        // Arrange
        var opCtx = new OperationContext();

        // Act
        using var op1 = opCtx.BeginOperation("SubmitOrder");
        using var op2 = opCtx.BeginOperation("ValidateOrder");
        var stack = opCtx.OperationStack;

        // Assert
        // Format should be: "{id1},{name1} > {id2},{name2}"
        var parts = stack!.Split(" > ");
        Assert.That(parts.Length, Is.EqualTo(2), "Should have two operations separated by ' > '");

        var part1 = parts[0].Split(',');
        Assert.That(part1.Length, Is.EqualTo(2), "Each operation should have id,name");
        Assert.That(part1[0].Length, Is.EqualTo(8), "ID should be 8 characters");
        Assert.That(part1[1], Is.EqualTo("SubmitOrder"), "Name should match operation name");

        var part2 = parts[1].Split(',');
        Assert.That(part2[1], Is.EqualTo("ValidateOrder"), "Second operation name should match");
    }
}
