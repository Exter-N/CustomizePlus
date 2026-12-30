using System.Text.Json;

namespace CustomizePlus.Armatures.Conditions;

public abstract class ArmatureLeafCondition : ICondition<ArmatureContext>
{
    /// <inheritdoc/>
    public abstract bool Equals(ICondition<ArmatureContext>? other);

    /// <inheritdoc/>
    public abstract bool Evaluate(in ArmatureContext context);

    /// <inheritdoc/>
    public virtual ICondition<ArmatureContext> Reduce()
        => this;

    /// <inheritdoc/>
    public abstract void WriteJson(Utf8JsonWriter j);

    /// <inheritdoc/>
    public abstract ICondition<ArmatureContext> DeepCopy();

    /// <inheritdoc/>
    IEnumerable<ICondition<ArmatureContext>> ICondition<ArmatureContext>.Subconditions
        => [];

    /// <inheritdoc/>
    int ICondition<ArmatureContext>.RemoveSubconditions(
        Func<ICondition<ArmatureContext>, bool> predicate)
        => 0;

    /// <inheritdoc/>
    ICondition<ArmatureContext>? ICondition<ArmatureContext>.EditConditions(
        Func<ICondition<ArmatureContext>, ICondition<ArmatureContext>?> method)
        => method(this);
}
