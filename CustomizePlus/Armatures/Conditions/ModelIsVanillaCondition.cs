using System.Text.Json;
using CustomizePlus.Core.Extensions;

namespace CustomizePlus.Armatures.Conditions;

public sealed class ModelIsVanillaCondition(int slotIndex) : ArmatureLeafCondition
{
    public int SlotIndex { get; set; } = slotIndex;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is ModelIsVanillaCondition cond && SlotIndex == cond.SlotIndex;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var model = context.GetModel(SlotIndex);
        if (model is null)
            return false;

        var modelResourceHandle = model->ModelResourceHandle;
        if (modelResourceHandle is null)
            return false;

        return modelResourceHandle->FileName.AsSpan().StripPenumbraAdditionalData().IsVanillaResourcePath();
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new ModelIsVanillaCondition(SlotIndex);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "ModelIsVanilla"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteEndObject();
    }

    public static ModelIsVanillaCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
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

        return new ModelIsVanillaCondition(slotIndex);
    }
}
