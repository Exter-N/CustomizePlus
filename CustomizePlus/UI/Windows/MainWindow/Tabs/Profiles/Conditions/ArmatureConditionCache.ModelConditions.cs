using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Core.Extensions;
using CustomizePlus.Profiles.Data;
using ImSharp.ImNodes;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Interop;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

partial class ArmatureConditionCache
{
    private sealed class ModelExistsNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Model is loaded"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 2.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new ModelExistsCondition(DefaultSlotIndex);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not ModelExistsCondition modelExists)
                return false;

            var ret = false;
            var slot = modelExists.SlotIndex;
            Im.Item.SetNextWidthFull();
            if (SlotCombo("###Slot"u8, ref slot, ModelCombinedSlotsExtensions.AllHuman))
            {
                modelExists.SlotIndex = slot;
                ret = true;
            }

            return ret;
        }
    }

    private sealed class ModelIsVanillaNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Model is vanilla"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 2.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new ModelIsVanillaCondition(DefaultSlotIndex);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not ModelIsVanillaCondition modelIsVanilla)
                return false;

            var ret = false;
            var slot = modelIsVanilla.SlotIndex;
            Im.Item.SetNextWidthFull();
            if (SlotCombo("###Slot"u8, ref slot, ModelCombinedSlotsExtensions.AllHuman))
            {
                modelIsVanilla.SlotIndex = slot;
                ret = true;
            }

            return ret;
        }
    }

    private sealed class ModelPathContainsNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth,
        ActorObjectManager actorObjectManager)
        : ArmatureLeafNodeWithSuggestions(id, condition, setter, output, parent, depth, actorObjectManager),
            IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Model's path contains"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        protected override IEqualityComparer<StringU8> SuggestionComparer
            => StringU8Comparer.OrdinalIgnoreAsciiCase;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 4.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new ModelPathContainsCondition(DefaultSlotIndex, StringU8.Empty, false);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not ModelPathContainsCondition modelPathContains)
                return false;

            var ret = false;
            var slot = modelPathContains.SlotIndex;
            Im.Item.SetNextWidthFull();
            if (SlotCombo("###Slot"u8, ref slot, ModelCombinedSlotsExtensions.AllHuman))
            {
                modelPathContains.SlotIndex = slot;
                ret = true;
            }

            var needle = modelPathContains.Needle;
            if (DrawStringField("Contains:"u8, ref needle, drawerCache))
            {
                modelPathContains.Needle = needle;
                ret = true;
            }

            var wholeSegment = modelPathContains.WholeSegment;
            if (Im.Checkbox("Whole file/directory name"u8, ref wholeSegment))
            {
                modelPathContains.WholeSegment = wholeSegment;
                ret = true;
            }

            return ret;
        }

        protected override unsafe void PopulateSuggestions(HashSet<StringU8> suggestions,
            ActorObjectManager actorObjectManager, Profile profile)
        {
            if (Condition is not ModelPathContainsCondition modelPathContains)
                return;

            foreach (var modelRH in EnumerateModelResourceHandles(actorObjectManager, profile,
                         modelPathContains.SlotIndex))
            {
                var fileName = modelRH.Value->FileName.AsSpan().StripPenumbraAdditionalData();
                for (;;)
                {
                    var separator = fileName.IndexOfAny((byte)'\\', (byte)'/');
                    if (separator < 0)
                        break;

                    suggestions.Add(new StringU8(fileName[..separator], false));
                    fileName = fileName[(separator + 1)..];
                }

                // Force cloning of the strings.
                suggestions.Add(new StringU8(fileName, false));
            }
        }
    }

    private sealed class ModelAttributeNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth,
        ActorObjectManager actorObjectManager)
        : ArmatureLeafNodeWithSuggestions(id, condition, setter, output, parent, depth, actorObjectManager),
            IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Model has attribute"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 4.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new ModelAttributeCondition(DefaultSlotIndex, StringU8.Empty, null);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not ModelAttributeCondition modelAttribute)
                return false;

            var ret = false;
            var slot = modelAttribute.SlotIndex;
            Im.Item.SetNextWidthFull();
            if (SlotCombo("###Slot"u8, ref slot, ModelCombinedSlotsExtensions.AllHuman))
            {
                modelAttribute.SlotIndex = slot;
                ret = true;
            }

            var attribute = modelAttribute.Attribute;
            if (DrawStringField("Attribute:"u8, ref attribute, drawerCache))
            {
                modelAttribute.Attribute = attribute;
                ret = true;
            }

            if (Im.RadioButton("Enabled"u8, modelAttribute.Enabled is true) && modelAttribute.Enabled is not true)
            {
                modelAttribute.Enabled = true;
                ret = true;
            }

            Im.Line.Same();
            if (Im.RadioButton("Disabled"u8, modelAttribute.Enabled is false) && modelAttribute.Enabled is not false)
            {
                modelAttribute.Enabled = false;
                ret = true;
            }

            Im.Line.Same();
            if (Im.RadioButton("Both"u8, modelAttribute.Enabled is null) && modelAttribute.Enabled is not null)
            {
                modelAttribute.Enabled = null;
                ret = true;
            }

            return ret;
        }

        protected override unsafe void PopulateSuggestions(HashSet<StringU8> suggestions,
            ActorObjectManager actorObjectManager, Profile profile)
        {
            if (Condition is not ModelAttributeCondition modelAttribute)
                return;

            foreach (var modelRH in EnumerateModelResourceHandles(actorObjectManager, profile,
                         modelAttribute.SlotIndex))
            {
                // Force cloning of the strings.
                foreach (var attribute in modelRH.Value->Attributes.Keys)
                    suggestions.Add(new StringU8(attribute.AsSpan(), false));
            }
        }
    }

    private sealed class ModelShapeNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth,
        ActorObjectManager actorObjectManager)
        : ArmatureLeafNodeWithSuggestions(id, condition, setter, output, parent, depth, actorObjectManager),
            IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Model has shape"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 4.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new ModelShapeCondition(DefaultSlotIndex, StringU8.Empty, null);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not ModelShapeCondition modelShape)
                return false;

            var ret = false;
            var slot = modelShape.SlotIndex;
            Im.Item.SetNextWidthFull();
            if (SlotCombo("###Slot"u8, ref slot, ModelCombinedSlotsExtensions.AllHuman))
            {
                modelShape.SlotIndex = slot;
                ret = true;
            }

            var attribute = modelShape.ShapeKey;
            if (DrawStringField("Shape:"u8, ref attribute, drawerCache))
            {
                modelShape.ShapeKey = attribute;
                ret = true;
            }

            if (Im.RadioButton("Enabled"u8, modelShape.Enabled is true) && modelShape.Enabled is not true)
            {
                modelShape.Enabled = true;
                ret = true;
            }

            Im.Line.Same();
            if (Im.RadioButton("Disabled"u8, modelShape.Enabled is false) && modelShape.Enabled is not false)
            {
                modelShape.Enabled = false;
                ret = true;
            }

            Im.Line.Same();
            if (Im.RadioButton("Both"u8, modelShape.Enabled is null) && modelShape.Enabled is not null)
            {
                modelShape.Enabled = null;
                ret = true;
            }

            return ret;
        }

        protected override unsafe void PopulateSuggestions(HashSet<StringU8> suggestions,
            ActorObjectManager actorObjectManager, Profile profile)
        {
            if (Condition is not ModelShapeCondition modelShape)
                return;

            foreach (var modelRH in EnumerateModelResourceHandles(actorObjectManager, profile,
                         modelShape.SlotIndex))
            {
                // Force cloning of the strings.
                foreach (var shape in modelRH.Value->Shapes.Keys)
                    suggestions.Add(new StringU8(shape.AsSpan(), false));
            }
        }
    }
}
