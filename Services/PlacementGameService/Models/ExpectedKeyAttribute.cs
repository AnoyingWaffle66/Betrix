namespace PlacementGameService;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
public class ExpectedKeyAttribute : Attribute
{
    public Type KeyType { get; set; } = typeof(object);
    
    public ExpectedKeyAttribute(Type KeyType)
    {
        this.KeyType = KeyType;
    }

}
