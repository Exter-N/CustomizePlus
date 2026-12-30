using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public sealed class ModelExistsCondition(int slotIndex) : ArmatureLeafCondition
{
    public int SlotIndex { get; set; } = slotIndex;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is ModelExistsCondition cond && SlotIndex == cond.SlotIndex;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
        => context.GetModel(SlotIndex) is not null;

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new ModelExistsCondition(SlotIndex);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "ModelExists"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteEndObject();
    }

    public static ModelExistsCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var slotIndex = 0;
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SlotIndex"u8))
            {
                slotIndex = reader.GetInt32();
                continue;
            }

            reader.Skip();
        }

        return new ModelExistsCondition(slotIndex);
    }
}
