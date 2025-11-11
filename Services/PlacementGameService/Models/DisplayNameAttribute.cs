namespace PlacementGameService;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
public class DisplayNameAttribute : Attribute
{
    public string DisplayName { get; set; } = "";
    
    public  DisplayNameAttribute(string DisplayName)
    {
        this.DisplayName = DisplayName;
    }

}
