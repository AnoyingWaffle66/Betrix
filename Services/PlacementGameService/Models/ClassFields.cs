namespace PlacementGameService;

public class ClassFields
{
    public string FieldName { get; set; }
    public string Type { get; set; }
    public bool Required { get; set; } = false;
    
    public ClassFields(string FieldName, string Type)
    {
        this.FieldName = FieldName;
        this.Type = Type;
        this.Required = false;
    }

    public ClassFields(string FieldName, string Type, bool Required)
    {
        this.FieldName = FieldName;
        this.Type = Type;
        this.Required = Required;
    }

}
