using System.Text.Json;
using CustomizePlus.Core.Extensions;

namespace CustomizePlus.Armatures.Conditions;

public sealed class ModelPathContainsCondition(int slotIndex, StringU8 needle, bool wholeSegment)
    : ArmatureLeafCondition
{
    public int SlotIndex { get; set; } = slotIndex;

    public StringU8 Needle { get; set; } = needle;

    public bool WholeSegment { get; set; } = wholeSegment;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is ModelPathContainsCondition cond && SlotIndex == cond.SlotIndex && Needle == cond.Needle &&
           WholeSegment == cond.WholeSegment;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var model = context.GetModel(SlotIndex);
        if (model is null)
            return false;

        var modelResourceHandle = model->ModelResourceHandle;
        if (modelResourceHandle is null)
            return false;

        var path = modelResourceHandle->FileName.AsSpan().StripPenumbraAdditionalData();
        return WholeSegment
            ? path.ContainsPathSegmentCaseInsensitive(Needle)
            : path.ContainsCaseInsensitive(Needle);
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new ModelPathContainsCondition(SlotIndex, Needle, WholeSegment);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "ModelPathContains"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteString("Needle"u8, Needle);
        if (WholeSegment)
            j.WriteBoolean("WholeSegment"u8, true);
        j.WriteEndObject();
    }

    public static ModelPathContainsCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var slotIndex = 0;
        var needle = StringU8.Empty;
        var wholeSegment = false;
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SlotIndex"u8))
            {
                slotIndex = reader.GetInt32();
                continue;
            }

            if (reader.CheckProperty("Needle"u8))
            {
                if (!reader.TryReadUtf8String(out needle))
                    needle = StringU8.Empty;
                continue;
            }

            if (reader.CheckProperty("WholeSegment"u8))
            {
                wholeSegment = reader.GetBoolean();
                continue;
            }

            reader.Skip();
        }

        return new ModelPathContainsCondition(slotIndex, needle, wholeSegment);
    }
}
