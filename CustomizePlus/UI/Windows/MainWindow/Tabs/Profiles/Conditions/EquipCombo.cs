using Lumina.Extensions;
using Penumbra.GameData.Data;
using Penumbra.GameData.DataContainers;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public sealed class EquipCombo(
    ItemData itemData,
    IdentificationListEquipment identificationListEquipment,
    EquipSlot slot)
    : BaseItemCombo(itemData)
{
    private const string Nothing = EquipItem.Nothing;
    private const string SmallClothesNpc = "Smallclothes (NPC)";
    private const ushort SmallClothesNpcModel = 9903;

    public override StringU8 Label { get; } = new("###ItemCombo"u8);
    public readonly EquipSlot Slot = slot;

    protected override bool Identify(out EquipItem item)
    {
        if (!identificationListEquipment.Awaiter.IsCompleted || !identificationListEquipment
                .Between(CustomSetId, Slot, CustomVariant).TryGetFirst(out item))
            item = EquipItem.FromIds(default, default, CustomSetId, CustomWeaponId, CustomVariant, Slot.ToEquipType());

        return true;
    }

    protected override IEnumerable<CacheItem> GetItems()
    {
        var nothing = NothingItem(Slot);
        if (!ItemData.ByType.TryGetValue(Slot.ToEquipType(), out var list))
            return [new CacheItem(nothing)];

        var enumerable = list.AsEnumerable();
        if (Slot.IsEquipment())
            enumerable = enumerable.Append(SmallClothesItem(Slot));
        return enumerable.OrderBy(i => i.Name).Prepend(nothing).Select(e => new CacheItem(e));
    }

    private static ItemId NothingId(EquipSlot slot)
        => uint.MaxValue - 128 - (uint)slot.ToSlot();

    private static ItemId SmallclothesId(EquipSlot slot)
        => uint.MaxValue - 256 - (uint)slot.ToSlot();

    private static EquipItem NothingItem(EquipSlot slot)
        => new(Nothing, NothingId(slot), 0, 0, 0, 0, slot.ToEquipType(), 0, 0, 0);

    private static EquipItem SmallClothesItem(EquipSlot slot)
        => new(SmallClothesNpc, SmallclothesId(slot), 0, SmallClothesNpcModel, 0, 1, slot.ToEquipType(), 0, 0, 0);
}
