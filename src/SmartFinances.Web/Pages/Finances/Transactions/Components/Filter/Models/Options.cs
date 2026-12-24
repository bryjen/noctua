using ShadcnBlazor.Components.Select;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components.Filter.Models;

public abstract record Option(string Text)
{
    protected static readonly ThreadLocal<Random> ThreadLocalRandom = new(() => new Random());

    public abstract SelectDeclarativeNode ToNode();
}

public record FilterOption(string Text) : Option(Text)
{
    public override SelectDeclarativeNode ToNode()
    {
        return new SelectDeclarativeNode
        {
            Id = ThreadLocalRandom.Value!.Next(),
            Value = this,
            Text = Text
        };
    }
}

public record QueryOption(string Text, string OptionId) : Option(Text)
{
    public override SelectDeclarativeNode ToNode()
    {
        return new SelectDeclarativeNode
        {
            Id = ThreadLocalRandom.Value!.Next(),
            Value = this,
            Text = Text
        };
    }
}
