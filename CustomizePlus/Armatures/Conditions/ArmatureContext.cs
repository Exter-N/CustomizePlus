using System.Text.Json;
using CustomizePlus.Profiles;
using CustomizePlus.Profiles.Data;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Render;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;

namespace CustomizePlus.Armatures.Conditions;

public unsafe struct ArmatureContext(
    Profile profile,
    int templateIndex,
    CharacterBase* character,
    ReactivityState* reactivityState,
    ProfileManager? profileManager)
    : IConditionContext<ArmatureContext>
{
    public Profile Profile
        => profile;

    public static ICondition<ArmatureContext>? ParseCustomType(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj,
        StringU8 type)
    {
        if (type.StartsWith("Model"u8))
        {
            var rest = type.Span[5..];

            if (rest.SequenceEqual("Exists"u8))
                return ModelExistsCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("IsVanilla"u8))
                return ModelIsVanillaCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("PathContains"u8))
                return ModelPathContainsCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("Attribute"u8))
                return ModelAttributeCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("Shape"u8))
                return ModelShapeCondition.ReadJson(ref reader, obj);

            return null;
        }

        if (type.StartsWith("PartialSkeleton"u8))
        {
            var rest = type.Span[15..];

            if (rest.SequenceEqual("Exists"u8))
                return PartialSkeletonExistsCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("IsVanilla"u8))
                return PartialSkeletonIsVanillaCondition.ReadJson(ref reader, obj);

            if (rest.SequenceEqual("PathContains"u8))
                return PartialSkeletonPathContainsCondition.ReadJson(ref reader, obj);

            return null;
        }

        if (type.Equals("CustomizeValue"u8))
            return CustomizeValueCondition.ReadJson(ref reader, obj);

        if (type.Equals("SetId"u8))
            return SetIdCondition.ReadJson(ref reader, obj);

        return null;
    }

    /// <inheritdoc/>
    public ICondition<ArmatureContext>? GetRoot()
        => profile.Templates[templateIndex].Condition;

    /// <inheritdoc/>
    public void SetRoot(ICondition<ArmatureContext>? condition)
    {
        if (profileManager is null)
            throw new NotSupportedException($"This {nameof(ArmatureContext)} doesn't support setting conditions");

        profileManager.SetTemplateCondition(profile, templateIndex, condition, true);
    }

    public int GetEditorHashCode()
        => HashCode.Combine(profile, templateIndex);

    public readonly Model* GetModel(int slotIndex)
    {
        if (character is null || slotIndex < 0 || slotIndex >= character->SlotCount)
            return null;

        if (reactivityState is not null)
            reactivityState->ModelAddressFlags |= 1 << slotIndex;

        return character->Models[slotIndex];
    }

    public readonly uint GetAttributeMask(int slotIndex, Model* model)
    {
        if (model is null) // Should never happen, but C# doesn't have nullability annotations on pointers.
            return uint.MaxValue;

        if (reactivityState is not null)
            reactivityState->ModelAttributeFlags |= 1 << slotIndex;

        return model->EnabledAttributeIndexMask;
    }

    public readonly uint GetShapeKeyMask(int slotIndex, Model* model)
    {
        if (model is null) // Should never happen, but C# doesn't have nullability annotations on pointers.
            return 0u;

        if (reactivityState is not null)
            reactivityState->ModelShapeKeyFlags |= 1 << slotIndex;

        return model->EnabledShapeKeyIndexMask;
    }

    public readonly SkeletonResourceHandle* GetSkeletonResourceHandle(int skeletonIndex)
    {
        if (character is null)
            return null;

        var skeleton = character->Skeleton;
        if (skeleton is null || skeletonIndex < 0 || skeletonIndex >= skeleton->PartialSkeletonCount)
            return null;

        if (reactivityState is not null)
            reactivityState->SkeletonHandleFlags |= skeletonIndex;

        return skeleton->PartialSkeletons[skeletonIndex].SkeletonResourceHandle;
    }

    public readonly bool TryGetCustomizeValue(int offset, out byte value)
    {
        if (character is null || character->GetModelType() is not CharacterBase.ModelType.Human || offset < 0 ||
            offset >= CustomizeData.StructSize)
        {
            value = 0;
            return false;
        }

        if (reactivityState is not null)
            reactivityState->CustomizeArrayFlags |= 1 << offset;

        value = ((Human*)character)->Customize[offset];
        return true;
    }

    public readonly bool TryGetSetId(int slotIndex, out ushort id)
    {
        if (character is null || character->GetModelType() is not CharacterBase.ModelType.Human || slotIndex < 0)
        {
            id = 0;
            return false;
        }

        var human = (Human*)character;
        ReadOnlySpan<EquipmentModelId> ids;
        int index;
        if (slotIndex < 16)
        {
            ids = human->EquipmentModels;
            index = slotIndex;
        }
        else
        {
            ids = human->GlassesModels;
            index = slotIndex - 16;
        }

        if (index >= ids.Length)
        {
            id = 0;
            return false;
        }

        if (reactivityState is not null)
            reactivityState->SetIdFlags |= 1 << slotIndex;

        id = ids[index].Id;
        return true;
    }
}
