namespace PlacementGameService;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

public abstract class DTO
{

    internal DTO() { }
    
    public static string GetJson(Type classType)
    {

        if (!typeof(DTO).IsAssignableFrom(classType)) throw new ArgumentException($"{classType} Must Inharet DTO");

        var dict = new JsonArray();

        foreach (var val in classType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (val.GetCustomAttribute<SchemaIgnoreAttribute>() != null || val.GetCustomAttribute<JsonIgnoreAttribute>() != null) continue;
            var name = val.GetCustomAttribute<JsonPropertyNameAttribute>() != null ? val.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name : val.Name;
            var displayName = (val.GetCustomAttribute<DisplayNameAttribute>() == null) ? name : val.GetCustomAttribute<DisplayNameAttribute>()!.DisplayName;
            var type = GetJsonType(val);
            var required = val.GetCustomAttribute<RequiredAttribute>() == null ? false : true;
            var placeholder = (val.GetCustomAttribute<PlaceholderAttribute>() == null) ? "" : val.GetCustomAttribute<PlaceholderAttribute>()!.Placeholder;

            dict.Add(new JsonObject()
            {
                {"displayName", displayName},
                {"field", name},
                {"type", type},
                {"required", required},
                {"placeholder", placeholder}
            });


        }

        return JsonSerializer.Serialize(dict);
    }


    private static string GetJsonType(PropertyInfo propInfo)
    {
        var propType = propInfo.PropertyType;

        var typeString = GetNameFromType(propInfo.PropertyType);

        if (typeString != null) return typeString;

        if (propType.IsGenericType && propType.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            return GetDictionaryJsonType(propInfo);
        }

        if ((propType.IsArray || typeof(System.Collections.IEnumerable).IsAssignableFrom(propType)) && propType != typeof(string))
        {
            var type = GetNameFromType(propType.GetGenericArguments()[0]);
            return $"array ({type})";
        }

        return "object";
    }

    private static string GetDictionaryJsonType(PropertyInfo propInfo)
    {
        var expectedKeyAttribute = propInfo.GetCustomAttribute<ExpectedKeyAttribute>();
        var types = propInfo.PropertyType.GetGenericArguments();


        var key = expectedKeyAttribute == null ? GetNameFromType(types[0]) : GetNameFromType(expectedKeyAttribute.KeyType);
        var value = GetNameFromType(types[1]);

        string JsonType = $"key-value pairs ({key}, {value})";
        return JsonType;
    }

    public static string GetNameFromType(Type propType)
    {
        switch (propType.FullName)
        {
            case "System.Boolean": return "boolean";
            case "System.Byte": return "integer";
            case "System.SByte": return "integer";
            case "System.Int16": return "integer";
            case "System.UInt16": return "integer";
            case "System.Int32": return "integer";
            case "System.UInt32": return "integer";
            case "System.Int64": return "integer";
            case "System.UInt64": return "integer";
            case "System.Single": return "number";
            case "System.Double": return "number";
            case "System.Decimal": return "number";
            case "System.String": return "string";
            case "System.Char": return "string";
            case "System.DateTime": return "string (date-time)";
            case "System.Guid": return "string (uuid)";
            case "System.Object": return "object";
        }
        return null!;
    }

}
