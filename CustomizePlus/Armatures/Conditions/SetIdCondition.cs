using System.Text.Json;
using Penumbra.GameData.Enums;

namespace CustomizePlus.Armatures.Conditions;

public sealed class SetIdCondition(int slotIndex, HashSet<ushort> ids) : ArmatureLeafCondition
{
    public const ModelCombinedSlots SupportedSlots =
        ModelCombinedSlotsExtensions.AllEquipmentPieces | ModelCombinedSlotsExtensions.AllBonus;

    public int SlotIndex { get; set; } = slotIndex;

    public HashSet<ushort> Ids { get; set; } = ids;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is SetIdCondition cond && SlotIndex == cond.SlotIndex && Ids.SequenceEqual(cond.Ids);

    /// <inheritdoc/>
    public override bool Evaluate(in ArmatureContext context)
        => context.TryGetSetId(SlotIndex, out var id) && Ids.Contains(id);

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new SetIdCondition(SlotIndex, [.. Ids]);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "SetId"u8);
        j.WriteNumber("SlotIndex"u8, SlotIndex);
        j.WriteStartArray("Ids"u8);
        foreach (var id in Ids)
            j.WriteNumberValue(id);
        j.WriteEndArray();
        j.WriteEndObject();
    }

    public static SetIdCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var slotIndex = 0;
        var ids = new HashSet<ushort>();
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("SlotIndex"u8))
            {
                slotIndex = reader.GetInt32();
                continue;
            }

            if (reader.CheckProperty("Ids"u8))
            {
                ids.Clear();
                var array = reader.CreateObjectLimit();
                while (array.Read(ref reader))
                {
                    if (reader.TokenType is not JsonTokenType.Number)
                        continue;

                    ids.Add(reader.GetUInt16());
                }

                continue;
            }

            reader.Skip();
        }

        return new SetIdCondition(slotIndex, ids);
    }
}
