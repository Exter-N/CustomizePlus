using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public sealed class ModelAttributeCondition(int slotIndex, StringU8 attribute, bool? enabled) : ArmatureLeafCondition
{
    public int SlotIndex { get; set; } = slotIndex;

    public StringU8 Attribute { get; set; } = attribute;

    // Use NotCondition(ModelAttributeCondition) to do "does not exist or is in the other state".
    public bool? Enabled { get; set; } = enabled;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is ModelAttributeCondition cond && SlotIndex == cond.SlotIndex && Attribute == cond.Attribute &&
           Enabled == cond.Enabled;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var model = context.GetModel(SlotIndex);
        if (model is null)
            return false;

        var index = model->GetAttributeIndex(Attribute);
        if (index < 0)
            return false;

        return Enabled switch
        {
            null => true,
            true => (context.GetAttributeMask(SlotIndex, model) & (1u << index)) is not 0u,
            false => (context.GetAttributeMask(SlotIndex, model) & (1u << index)) is 0u,
        };
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new ModelAttributeCondition(SlotIndex, Attribute, Enabled);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "ModelAttribute"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteString("Attribute"u8, Attribute);
        if (Enabled is { } enabled)
            j.WriteBoolean("Enabled"u8, enabled);
        j.WriteEndObject();
    }

    public static ModelAttributeCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var slotIndex = 0;
        var attribute = StringU8.Empty;
        bool? enabled = null;
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SlotIndex"u8))
            {
                slotIndex = reader.GetInt32();
                continue;
            }

            if (reader.CheckProperty("Attribute"u8))
            {
                if (!reader.TryReadUtf8String(out attribute))
                    attribute = StringU8.Empty;
                continue;
            }

            if (reader.CheckProperty("Enabled"u8))
            {
                if (reader.TokenType is JsonTokenType.Null)
                    enabled = null;
                else
                    enabled = reader.GetBoolean();
                continue;
            }

            reader.Skip();
        }

        return new ModelAttributeCondition(slotIndex, attribute, enabled);
    }
}
