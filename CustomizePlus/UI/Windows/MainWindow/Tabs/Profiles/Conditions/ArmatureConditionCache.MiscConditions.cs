using CustomizePlus.Armatures.Conditions;
using ImSharp.ImNodes;
using Penumbra.GameData.DataContainers;
using Penumbra.GameData.Enums;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

partial class ArmatureConditionCache
{
    private sealed class SetIdNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth,
        IdentificationListEquipment identificationListEquipment,
        EquipCombo[] equipCombos,
        BonusItemCombo[] bonusItemCombos)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        private bool _itemsValid = false;
        private List<(ushort ModelId, StringU8 Name, StringU8 Label)> _items = [];

        public static ReadOnlySpan<byte> TypeTitle
            => "Item is equipped"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(5.0f, 7.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new SetIdCondition(DefaultSlotIndex, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not SetIdCondition setId)
                return false;

            var ret = false;
            var slot = setId.SlotIndex;
            Im.Item.SetNextWidth((Im.ContentRegion.Available.X - Im.Style.ItemSpacing.X) * 0.5f);
            if (SlotCombo("###Slot"u8, ref slot, SetIdCondition.SupportedSlots))
            {
                setId.SlotIndex = slot;
                ret = true;
            }

            if (slot < 16)
                ret |= DrawAddItem(setId, equipCombos, slot);
            else
                ret |= DrawAddItem(setId, bonusItemCombos, slot - 16);

            if (!_itemsValid)
            {
                PopulateItems(setId, ((uint)slot).ToEquipSlot());
                _itemsValid = true;
            }

            ret |= DrawItems(setId);

            if (ret)
            {
                _itemsValid = false;
                _items.Clear();
            }

            return ret;
        }

        private static bool DrawAddItem<T>(SetIdCondition setId, T[] combos, int comboIndex)
            where T : BaseItemCombo
        {
            if (comboIndex >= combos.Length)
                return false;

            Im.Line.Same();
            using var color = ImGuiColor.ChildBackground.Push(Rgba32.Transparent);
            return combos[comboIndex].Draw("Add an item"u8, out var item, Im.ContentRegion.Available.X) &&
                   setId.Ids.Add(item.PrimaryId);
        }

        private void PopulateItems(SetIdCondition setId, EquipSlot slot)
        {
            foreach (var id in setId.Ids.Order())
            {
                var success = false;
                foreach (var item in identificationListEquipment.Between(id, slot).OrderBy(item => item.Name))
                {
                    success = true;
                    _items.Add((id, new StringU8(item.Name), new StringU8($"[{id}] {item.Name}")));
                }

                if (!success)
                    _items.Add((id, StringU8.Empty, new StringU8($"[{id}] {(id is 0 ? "Nothing" : "Unknown")}")));
            }
        }

        private bool DrawItems(SetIdCondition setId)
        {
            var ret = false;
            using var list = Im.ListBox.Begin("###Ids"u8, Im.ContentRegion.Available);
            foreach (var (id, name, label) in _items)
            {
                Im.Selectable(label);
                if (Im.Item.Hovered())
                    Im.Tooltip.Set(
                        name.IsEmpty
                            ? $"Right-click to remove all items with model ID {id} from this condition."
                            : $"{name}\n\nRight-click to remove all items with model ID {id} from this condition.",
                        true);
                if (Im.Item.RightClicked())
                    ret |= setId.Ids.Remove(id);
            }

            return ret;
        }
    }

    private sealed class RaceNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 0;

        private static readonly byte[] Values =
        [
            .. Race.Values.Where(static race => race is not Race.Unknown)
                .Select(static race => (byte)race)
        ];

        private static readonly StringU8 ItemsDescription = new("races"u8);

        public static ReadOnlySpan<byte> TypeTitle
            => "Race"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 3.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            return SetButtons.DrawCombo("###Values"u8, customize.Values, Values, static race => ((Race)race).ToNameU8(),
                ItemsDescription);
        }
    }

    private sealed class GenderNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 1;

        private const byte Male = (byte)Gender.Male;
        private const byte Female = (byte)Gender.Female;

        public static ReadOnlySpan<byte> TypeTitle
            => "Gender"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 2.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            var ret = false;
            var male = customize.Values.Contains(Male);
            var female = customize.Values.Contains(Female);
            if (Im.Checkbox("Male"u8, ref male))
                ret |= male ? customize.Values.Add(Male) : customize.Values.Remove(Male);
            Im.Line.Same();
            if (Im.Checkbox("Female"u8, ref female))
                ret |= female ? customize.Values.Add(Female) : customize.Values.Remove(Female);

            return ret;
        }
    }

    private sealed class ClanNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 4;

        private static readonly byte[] Values =
        [
            .. SubRace.Values.Where(static clan => clan is not SubRace.Unknown)
                .Select(static clan => (byte)clan)
        ];

        private static readonly StringU8 ItemsDescription = new("clans"u8);

        public static ReadOnlySpan<byte> TypeTitle
            => "Clan"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 3.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            return SetButtons.DrawCombo("###Values"u8, customize.Values, Values,
                static clan => ((SubRace)clan).ToNameU8(), ItemsDescription);
        }
    }

    private sealed class FaceNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 5;

        public static ReadOnlySpan<byte> TypeTitle
            => "Face"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 3.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            var ret = false;
            for (byte i = 1; i <= 8; ++i)
            {
                if ((i & 3) is not 1)
                    Im.Line.Same();

                var included = customize.Values.Contains(i);
                if (Im.Checkbox($"{i}", ref included))
                    ret |= included ? customize.Values.Add(i) : customize.Values.Remove(i);
            }

            return ret;
        }
    }

    private sealed class HairNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 6;

        private byte _newValue;

        private static readonly StringU8 ItemsDescription = new("hairstyles"u8);

        public static ReadOnlySpan<byte> TypeTitle
            => "Hairstyle"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 3.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            var ret = SetButtons.DrawCombo("###Values"u8, customize.Values, [],
                static value => new StringU8($"{value}"), ItemsDescription);

            Im.Cursor.FrameAlign();
            Im.Text("Add a hairstyle:"u8);
            Im.Line.SameInner();
            Im.Item.SetNextWidth(Im.Font.CalculateSize("mmm"u8).X);
            Im.Drag("###newValue"u8, ref _newValue, "%hhu"u8, speed: 0.25f);
            Im.Line.SameInner();
            if (ImEx.Icon.Button(LunaStyle.AddObjectIcon, disabled: customize.Values.Contains(_newValue)))
                ret |= customize.Values.Add(_newValue);

            return ret;
        }
    }

    private sealed class RacialFeatureNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public const int Offset = 22;

        public static ReadOnlySpan<byte> TypeTitle
            => "Tail Shape / Ear Shape"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 3.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new CustomizeValueCondition(Offset, []);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition { Offset: Offset } customize)
                return false;

            var ret = false;
            for (byte i = 1; i <= 8; ++i)
            {
                if ((i & 3) is not 1)
                    Im.Line.Same();

                var included = customize.Values.Contains(i);
                if (Im.Checkbox($"{i}", ref included))
                    ret |= included ? customize.Values.Add(i) : customize.Values.Remove(i);
            }

            return ret;
        }
    }

    // This is only used to represent customize value nodes that were entered into the JSON externally (i.e. by hand).
    // It is read-only and there is no way for a user to create one from within the plugin, unlike specialized nodes.
    private sealed class CustomizeValueNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : ArmatureLeafNode(id, condition, setter, output, parent, depth)
    {
        protected override ReadOnlySpan<byte> Title
            => "Customize value"u8;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 3.0f));

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not CustomizeValueCondition customize)
                return false;

            Im.Text($"Offset: {customize.Offset}");
            Im.TextWrapped($"Values: {string.Join(", ", customize.Values)}");
            return false;
        }
    }
}
