using System.Text.Json;
using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Templates.Data;

namespace CustomizePlus.Profiles.Data;

public readonly record struct ProfileTemplate(
    Template Template,
    bool Enabled = true,
    ICondition<ArmatureContext>? Condition = null)
{
    public void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("TemplateId"u8, Template.UniqueId);
        j.WriteBoolean("Enabled"u8, Enabled);
        if (Condition is { } cond)
        {
            j.WritePropertyName("Condition"u8);
            cond.WriteJson(j);
        }
        j.WriteEndObject();
    }

    //Loading is in ProfileManager
}
