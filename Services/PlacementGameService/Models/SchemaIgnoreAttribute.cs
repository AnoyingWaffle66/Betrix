namespace PlacementGameService;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
public class SchemaIgnoreAttribute : Attribute
{
}