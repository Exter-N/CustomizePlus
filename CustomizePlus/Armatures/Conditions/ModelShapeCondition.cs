using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public sealed class ModelShapeCondition(int slotIndex, StringU8 shapeKey, bool? enabled) : ArmatureLeafCondition
{
    public int SlotIndex { get; set; } = slotIndex;

    public StringU8 ShapeKey { get; set; } = shapeKey;

    // Use NotCondition(ModelShapeKeyCondition) to do "does not exist or is in the other state".
    public bool? Enabled { get; set; } = enabled;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is ModelShapeCondition cond && SlotIndex == cond.SlotIndex && ShapeKey == cond.ShapeKey &&
           Enabled == cond.Enabled;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var model = context.GetModel(SlotIndex);
        if (model is null)
            return false;

        var index = model->GetShapeIndex(ShapeKey);
        if (index < 0)
            return false;

        return Enabled switch
        {
            null => true,
            true => (context.GetShapeKeyMask(SlotIndex, model) & (1u << index)) is not 0u,
            false => (context.GetShapeKeyMask(SlotIndex, model) & (1u << index)) is 0u,
        };
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new ModelShapeCondition(SlotIndex, ShapeKey, Enabled);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "ModelShape"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteString("ShapeKey"u8, ShapeKey);
        if (Enabled is { } enabled)
            j.WriteBoolean("Enabled"u8, enabled);
        j.WriteEndObject();
    }

    public static ModelShapeCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var slotIndex = 0;
        var shapeKey = StringU8.Empty;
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

            if (reader.CheckProperty("ShapeKey"u8))
            {
                if (!reader.TryReadUtf8String(out shapeKey))
                    shapeKey = StringU8.Empty;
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

        return new ModelShapeCondition(slotIndex, shapeKey, enabled);
    }
}
