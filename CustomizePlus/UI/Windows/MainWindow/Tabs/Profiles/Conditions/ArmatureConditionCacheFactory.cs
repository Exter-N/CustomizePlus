using CustomizePlus.Armatures.Conditions;
using Penumbra.GameData.Data;
using Penumbra.GameData.DataContainers;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Interop;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public sealed class ArmatureConditionCacheFactory(
    IdentificationListEquipment identificationListEquipment,
    ItemData itemData,
    ActorObjectManager actorObjectManager) : IUiService
{
    private EquipCombo[] _equipCombos =
        CreateEquipCombos(itemData, identificationListEquipment);

    private BonusItemCombo[] _bonusItemCombos =
        CreateBonusItemCombos(itemData, identificationListEquipment);

    public ArmatureConditionCache Create(in ArmatureContext context)
        => new(context, identificationListEquipment, actorObjectManager, _equipCombos, _bonusItemCombos);

    private static EquipCombo[] CreateEquipCombos(ItemData itemData,
        IdentificationListEquipment identificationListEquipment)
        =>
        [
            .. EquipSlotExtensions.EqdpSlots.Select(slot => new EquipCombo(itemData, identificationListEquipment, slot))
        ];

    private static BonusItemCombo[] CreateBonusItemCombos(ItemData itemData,
        IdentificationListEquipment identificationListEquipment)
        =>
        [
            .. BonusExtensions.AllFlags.Order()
                .Select(slot => new BonusItemCombo(itemData, identificationListEquipment, slot))
        ];
}
