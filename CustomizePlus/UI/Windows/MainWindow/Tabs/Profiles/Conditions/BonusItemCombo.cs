using Lumina.Extensions;
using Penumbra.GameData.Data;
using Penumbra.GameData.DataContainers;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public sealed class BonusItemCombo(
    ItemData itemData,
    IdentificationListEquipment identificationListEquipment,
    BonusItemFlag slot)
    : BaseItemCombo(itemData)
{
    public override StringU8 Label { get; } = new("###ItemCombo"u8);
    public readonly BonusItemFlag Slot = slot;

    protected override bool Identify(out EquipItem item)
    {
        if (!identificationListEquipment.Awaiter.IsCompleted || !identificationListEquipment
                .Between(CustomSetId, Slot.ToEquipSlot(), CustomVariant).TryGetFirst(out item))
            item = EquipItem.FromIds(default, default, CustomSetId, CustomWeaponId, CustomVariant, Slot.ToEquipType());

        return true;
    }

    protected override IEnumerable<CacheItem> GetItems()
    {
        var nothing = EquipItem.BonusItemNothing(Slot);
        return ItemData.ByType[Slot.ToEquipType()].OrderBy(i => i.Id.Id).Prepend(nothing)
            .Select(i => new CacheItem(i));
    }
}
