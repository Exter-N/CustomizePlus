using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public sealed class PartialSkeletonExistsCondition(int skeletonIndex) : ArmatureLeafCondition
{
    public int SkeletonIndex { get; set; } = skeletonIndex;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is PartialSkeletonExistsCondition cond && SkeletonIndex == cond.SkeletonIndex;

    /// <inheritdoc/>
    public override unsafe bool Evaluate(in ArmatureContext context)
        => context.GetSkeletonResourceHandle(SkeletonIndex) is not null;

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new PartialSkeletonExistsCondition(SkeletonIndex);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "PartialSkeletonExists"u8);
        j.WriteNumber("SkeletonIndex"u8, SkeletonIndex);
        j.WriteEndObject();
    }

    public static PartialSkeletonExistsCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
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

        return new PartialSkeletonExistsCondition(skeletonIndex);
    }
}
