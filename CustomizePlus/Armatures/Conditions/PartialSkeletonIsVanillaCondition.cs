using System.Text.Json;
using CustomizePlus.Core.Extensions;

namespace CustomizePlus.Armatures.Conditions;

public sealed class PartialSkeletonIsVanillaCondition(int skeletonIndex) : ArmatureLeafCondition
{
    public int SkeletonIndex { get; set; } = skeletonIndex;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is PartialSkeletonIsVanillaCondition cond && SkeletonIndex == cond.SkeletonIndex;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
    {
        var skeletonResourceHandle = context.GetSkeletonResourceHandle(SkeletonIndex);
        if (skeletonResourceHandle is null)
            return false;

        return skeletonResourceHandle->FileName.AsSpan().StripPenumbraAdditionalData().IsVanillaResourcePath();
    }

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new PartialSkeletonIsVanillaCondition(SkeletonIndex);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "PartialSkeletonIsVanilla"u8);
        j.WriteNumber("SkeletonIndex"u8, SkeletonIndex);
        j.WriteEndObject();
    }

    public static PartialSkeletonIsVanillaCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var skeletonIndex = 0;
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SkeletonIndex"u8))
            {
                skeletonIndex = reader.GetInt32();
                continue;
            }

            reader.Skip();
        }

        return new PartialSkeletonIsVanillaCondition(skeletonIndex);
    }
}
