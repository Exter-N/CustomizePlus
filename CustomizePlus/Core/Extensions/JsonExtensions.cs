using System.Buffers;
using System.Text.Json;
using Newtonsoft.Json.Linq;

namespace CustomizePlus.Core.Extensions;

internal static class JsonExtensions
{
    public static void ExtractFileSystemPath(this JObject obj, DataPath path)
    {
        if (obj["FileSystemPath"] is not JObject pathObj)
            return;

        path.Folder = pathObj["Folder"]?.ToObject<string>() ?? string.Empty;
        path.SortName = pathObj["SortName"]?.ToObject<string>();
    }

    public static bool ReadFileSystemPath(this scoped ref Utf8JsonReader reader, DataPath path)
    {
        if (!reader.CheckProperty("FileSystemPath"u8))
            return false;

        var obj = reader.CreateObjectLimit();
        while (obj.Read(ref reader))
        {
            if (reader.CheckProperty("Folder"u8))
                path.Folder = reader.GetString() ?? string.Empty;
            else if (reader.CheckProperty("SortName"u8))
                path.SortName = reader.GetString();
            else
                reader.Skip();
        }

        return true;
    }

    public static void AddFileSystemPath(this JObject obj, DataPath path)
    {
        if (path.IsDefault)
            return;

        obj["FileSystemPath"] = new JObject
        {
            ["Folder"] = path.Folder,
            ["SortName"] = path.SortName,
        };
    }

    public static void WriteFileSystemPath(this Utf8JsonWriter j, DataPath path)
    {
        if (path.IsDefault)
            return;

        j.WriteStartObject("FileSystemPath"u8);
        j.WriteString("Folder"u8, path.Folder);
        j.WriteString("SortName"u8, path.SortName);
        j.WriteEndObject();
    }

    /// <summary> Read a number property from a single object regardless of property order in this object. </summary>
    /// <param name="property"> The name of the requested property. </param>
    /// <param name="value"> The parsed value for that property on success or default on failure. </param>
    /// <returns> The reason for failure or success. </returns>
    /// <remarks> Assumes a starting point on a StartObject. </remarks>
    /// <seealso cref="Luna.JsonFunctions.TryPeekStringProperty"/>
    public static JsonFunctions.PeekError TryPeekNumberProperty(this scoped ref Utf8JsonReader reader, ReadOnlySpan<byte> property, out int value)
    {
        // We create a copy of the reader to be independent of the order of properties.
        var objectReader = reader.CreateObjectReader();
        value = 0;
        var nonEnumPropertyEncountered = false;
        var success                    = false;
        // Read all tokens.
        while (objectReader.Read())
        {
            // If the token is a property, check if it is the version property.
            if (objectReader.Reader.TokenType is JsonTokenType.PropertyName)
            {
                if (objectReader.Reader.ValueTextEquals(property))
                {
                    // Version properties will be parsed, If this all succeeds, break out of the loop.
                    if (!objectReader.Read() || !objectReader.Reader.TryGetInt32(out value))
                        return JsonFunctions.PeekError.Invalid;

                    success = true;
                    break;
                }

                // If we encounter a different property first, skip it and mark that.
                objectReader.Reader.Skip();
                nonEnumPropertyEncountered = true;
            }
            // If we encounter a different object, skip it and mark that. (This should be invalid JSON?)
            else if (objectReader.Reader.TokenType is JsonTokenType.StartObject)
            {
                objectReader.Reader.Skip();
                nonEnumPropertyEncountered = true;
            }
        }

        // We iterated all tokens without encountering a version property or an end.
        if (!success)
            return objectReader.Reader.TokenType is JsonTokenType.EndObject ? JsonFunctions.PeekError.Missing : JsonFunctions.PeekError.Malformed;

        // If we did not skip any properties, we can use the copied readers position.
        if (!nonEnumPropertyEncountered)
            reader = objectReader.Reader;

        return JsonFunctions.PeekError.Success;
    }
}
