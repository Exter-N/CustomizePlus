using System.Diagnostics.Contracts;
using System.Runtime.CompilerServices;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Graphics.Scene;

namespace CustomizePlus.Armatures.Conditions;

/// <summary>
/// Captures the state needed to detect changes on a character that should trigger re-evaluation of conditions.
/// </summary>
/// <remarks>
/// Change detection can be performed on several characters each re-render, and therefore should be optimized for speed.
/// </remarks>
public struct ReactivityState
{
    public static readonly ReactivityState Default = new()
    {
        Hash = Fnv64OffsetBasis,
    };

    public ulong Hash;

    public int ModelAddressFlags;

    // Note: attributes and shape keys aren't watched on slots where addresses aren't also watched.
    // Not watching the address means the attribute and shape bits can change meaning unnoticed.
    public int ModelAttributeFlags;
    public int ModelShapeKeyFlags;

    public int SkeletonHandleFlags;

    // 8.0 considerations: this field may have to be widened if we want to be able to watch bytes beyond 31.
    public int CustomizeArrayFlags;

    public int SetIdFlags;

    [Pure]
    public readonly unsafe ulong CalculateHash(CharacterBase* character)
    {
        if (character is null)
            return Fnv64OffsetBasis;

        var hash = Fnv64OffsetBasis;
        if (ModelAddressFlags is not 0)
            hash = UpdateHashWithModelData(hash, character);

        if (SkeletonHandleFlags is not 0)
            hash = UpdateHashWithSkeletonData(hash, character);

        if (CustomizeArrayFlags is not 0)
            hash = UpdateHashWithCustomizeData(hash, character);

        if (SetIdFlags is not 0)
            hash = UpdateHashWithSetIdData(hash, character);

        return hash;
    }

    [Pure]
    private readonly unsafe ulong UpdateHashWithModelData(ulong hash, CharacterBase* character)
    {
        var maxFlags = unchecked((1 << character->SlotCount) - 1);
        var addressFlags = ModelAddressFlags & maxFlags;
        while (addressFlags is not 0)
        {
            // Take the least significant 1.
            var flag = unchecked(addressFlags & -addressFlags);
            var model = character->Models[BitOperations.TrailingZeroCount(flag)];
            hash = UpdateHash(hash, (ulong)model);
            if ((ModelAttributeFlags & flag) is not 0)
            {
                var attributes = model is null ? uint.MaxValue : model->EnabledAttributeIndexMask;
                hash = UpdateHash(hash, attributes);
            }

            if ((ModelShapeKeyFlags & flag) is not 0)
            {
                var shapeKeys = model is null ? 0u : model->EnabledShapeKeyIndexMask;
                hash = UpdateHash(hash, shapeKeys);
            }

            addressFlags &= ~flag;
        }

        return hash;
    }

    [Pure]
    private readonly unsafe ulong UpdateHashWithSkeletonData(ulong hash, CharacterBase* character)
    {
        var skeleton = character->Skeleton;
        if (skeleton is null)
            return hash;

        var maxFlags = unchecked((1 << skeleton->PartialSkeletonCount) - 1);
        var handleFlags = SkeletonHandleFlags & maxFlags;
        while (handleFlags is not 0)
        {
            // Take the least significant 1.
            var flag = unchecked(handleFlags & -handleFlags);
            ref var partial = ref skeleton->PartialSkeletons[BitOperations.TrailingZeroCount(flag)];
            hash = UpdateHash(hash, (ulong)partial.SkeletonResourceHandle);

            handleFlags &= ~flag;
        }

        return hash;
    }

    [Pure]
    private readonly unsafe ulong UpdateHashWithCustomizeData(ulong hash, CharacterBase* character)
    {
        const int maxFlags = unchecked((1 << CustomizeData.StructSize) - 1);

        if (character->GetModelType() is not CharacterBase.ModelType.Human)
            return hash;

        ref var customize = ref ((Human*)character)->Customize;
        var customizeFlags = CustomizeArrayFlags & maxFlags;
        while (customizeFlags is not 0)
        {
            // Take the least significant 1.
            var flag = unchecked(customizeFlags & -customizeFlags);
            hash = UpdateHash(hash, customize[BitOperations.TrailingZeroCount(flag)]);

            customizeFlags &= ~flag;
        }

        return hash;
    }

    [Pure]
    private readonly unsafe ulong UpdateHashWithSetIdData(ulong hash, CharacterBase* character)
    {
        if (character->GetModelType() is not CharacterBase.ModelType.Human)
            return hash;

        var human = (Human*)character;
        hash = UpdateHashWithSetIdData(hash, human->EquipmentModels, SetIdFlags & 0xFFFF);
        hash = UpdateHashWithSetIdData(hash, human->GlassesModels, SetIdFlags >> 16);

        return hash;
    }

    [Pure]
    private static ulong UpdateHashWithSetIdData(ulong hash, ReadOnlySpan<EquipmentModelId> ids, int flags)
    {
        flags &= unchecked((1 << ids.Length) - 1);
        while (flags is not 0)
        {
            // Take the least significant 1.
            var flag = unchecked(flags & -flags);
            hash = UpdateHash(hash, ids[BitOperations.TrailingZeroCount(flag)].Id);

            flags &= ~flag;
        }

        return hash;
    }

    // This is a variant of FNV-1a 64-bit, where we don't hash one byte per round, but one ulong.
    // The resulting hash is designed only to quickly detect changes in the observed fields.
    // It is not designed to be used as a dictionary key, let alone any cryptographic purpose.

    private const ulong Fnv64Prime = 0x00000100000001B3;
    private const ulong Fnv64OffsetBasis = 0xCBF29CE484222325;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [Pure]
    private static ulong UpdateHash(ulong hash, ulong input)
        => unchecked((hash ^ input) * Fnv64Prime);
}
