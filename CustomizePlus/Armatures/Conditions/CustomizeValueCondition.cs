using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public sealed class CustomizeValueCondition(int offset, HashSet<byte> values) : ArmatureLeafCondition
{
    public int Offset { get; } = offset;

    public HashSet<byte> Values { get; set; } = values;

    /// <inheritdoc/>
    public override bool Equals(ICondition<ArmatureContext>? other)
        => other is CustomizeValueCondition cond && Offset == cond.Offset && Values.SequenceEqual(cond.Values);

    /// <inheritdoc/>
    public override bool Evaluate(in ArmatureContext context)
        => context.TryGetCustomizeValue(Offset, out var value) && Values.Contains(value);

    /// <inheritdoc/>
    public override ICondition<ArmatureContext> DeepCopy()
        => new CustomizeValueCondition(Offset, [.. Values]);

    /// <inheritdoc/>
    public override void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteString("Type"u8, "CustomizeValue"u8);
        j.WriteNumber("Offset"u8, Offset);
        j.WriteStartArray("Values"u8);
        foreach (var value in Values)
            j.WriteNumberValue(value);
        j.WriteEndArray();
        j.WriteEndObject();
    }

    public static CustomizeValueCondition ReadJson(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var offset = 0;
        var values = new HashSet<byte>();
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("Offset"u8))
            {
                offset = reader.GetInt32();
                continue;
            }

            if (reader.CheckProperty("Values"u8))
            {
                values.Clear();
                var array = reader.CreateObjectLimit();
                while (array.Read(ref reader))
                {
                    if (reader.TokenType is not JsonTokenType.Number)
                        continue;

                    values.Add(reader.GetByte());
                }

                continue;
            }

            reader.Skip();
        }

        return new CustomizeValueCondition(offset, values);
    }
}
