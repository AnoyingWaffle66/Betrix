namespace PlacementGameService;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
public class PlaceholderAttribute : Attribute
{
    public string Placeholder { get; set; } = "";

    public PlaceholderAttribute(string placeholder)
    {
        this.Placeholder = placeholder;
    }

}
