using System.Text.Json;
using CustomizePlus.Core.Extensions;

namespace CustomizePlus.Armatures.Conditions;

public sealed class PartialSkeletonPathContainsCondition(int skeletonIndex, StringU8 needle, bool wholeSegment)
    : ArmatureLeafCondition
{
    public int SkeletonIndex { get; set; } = skeletonIndex;

    public StringU8 Needle { get; set; } = needle;

    public bool WholeSegment { get; set; } = wholeSegment;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is PartialSkeletonPathContainsCondition cond && SkeletonIndex == cond.SkeletonIndex &&
           Needle == cond.Needle && WholeSegment == cond.WholeSegment;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var skeletonResourceHandle = context.GetSkeletonResourceHandle(SkeletonIndex);
        if (skeletonResourceHandle is null)
            return false;

        var path = skeletonResourceHandle->FileName.AsSpan().StripPenumbraAdditionalData();
        return WholeSegment
            ? path.ContainsPathSegmentCaseInsensitive(Needle)
            : path.ContainsCaseInsensitive(Needle);
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new PartialSkeletonPathContainsCondition(SkeletonIndex, Needle, WholeSegment);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "PartialSkeletonPathContains"u8);
        j.WriteNumber("SkeletonIndex"u8, SkeletonIndex);
        j.WriteString("Needle"u8, Needle);
        if (WholeSegment)
            j.WriteBoolean("WholeSegment"u8, true);
        j.WriteEndObject();
    }

    public static PartialSkeletonPathContainsCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var skeletonIndex = 0;
        var needle = StringU8.Empty;
        var wholeSegment = false;
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SkeletonIndex"u8))
            {
                skeletonIndex = reader.GetInt32();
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

        return new PartialSkeletonPathContainsCondition(skeletonIndex, needle, wholeSegment);
    }
}
