using System.Text.Json;
using CustomizePlus.Templates.Data;

namespace CustomizePlus.Profiles.Data;

public readonly record struct ProfileTemplate(
    Template Template,
    bool Enabled = true)
{
    public void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("TemplateId"u8, Template.UniqueId);
        j.WriteBoolean("Enabled"u8, Enabled);
        j.WriteEndObject();
    }

    //Loading is in ProfileManager
}
