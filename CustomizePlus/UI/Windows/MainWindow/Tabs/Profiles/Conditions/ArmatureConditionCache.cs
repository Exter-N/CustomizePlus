using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Profiles;
using CustomizePlus.Profiles.Data;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using ImSharp.ImNodes;
using Penumbra.GameData.DataContainers;
using Penumbra.GameData.Enums;
using Penumbra.GameData.Interop;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public sealed partial class ArmatureConditionCache(
    ArmatureContext context,
    IdentificationListEquipment identificationListEquipment,
    ActorObjectManager actorObjectManager,
    EquipCombo[] equipCombos,
    BonusItemCombo[] bonusItemCombos)
    : ConditionDrawerCache<ArmatureContext>(context)
{
    private const int DefaultSlotIndex = 1;
    private const int DefaultPartialSkeletonIndex = 0;

    private bool _openNewConditionMenu = false;
    private ArmatureLeafNode? _oldNode;
    private Action<ICondition<ArmatureContext>>? _newConditionSetter;

    /// <inheritdoc/>
    public override bool Draw()
    {
        var ret = base.Draw();
        ret |= DrawNewConditionMenu();

        return ret;
    }

    /// <inheritdoc/>
    protected override bool CreateNewCondition(Action<ICondition<ArmatureContext>> setter)
    {
        _openNewConditionMenu = true;
        _newConditionSetter = setter;
        return false;
    }

    /// <inheritdoc/>
    protected override CustomNode? HandleCustomCondition(Action<ICondition<ArmatureContext>?> setter,
        ICondition<ArmatureContext> condition, ParentConditionType parent, byte depth)
    {
        ArmatureLeafNode? node = condition switch
        {
            SetIdCondition => new SetIdNode(IdCounter++, condition, setter, IdCounter++, parent, depth,
                identificationListEquipment, equipCombos, bonusItemCombos),
            CustomizeValueCondition customize => customize.Offset switch
            {
                RaceNode.Offset => new RaceNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
                GenderNode.Offset => new GenderNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
                ClanNode.Offset => new ClanNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
                FaceNode.Offset => new FaceNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
                HairNode.Offset => new HairNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
                RacialFeatureNode.Offset => new RacialFeatureNode(IdCounter++, condition, setter, IdCounter++, parent,
                    depth),
                _ => new CustomizeValueNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
            },
            ModelExistsCondition => new ModelExistsNode(IdCounter++, condition, setter, IdCounter++, parent, depth),
            ModelIsVanillaCondition => new ModelIsVanillaNode(IdCounter++, condition, setter, IdCounter++, parent,
                depth),
            ModelPathContainsCondition => new ModelPathContainsNode(IdCounter++, condition, setter, IdCounter++, parent,
                depth, actorObjectManager),
            ModelAttributeCondition => new ModelAttributeNode(IdCounter++, condition, setter, IdCounter++, parent,
                depth, actorObjectManager),
            ModelShapeCondition => new ModelShapeNode(IdCounter++, condition, setter, IdCounter++, parent, depth,
                actorObjectManager),
            PartialSkeletonExistsCondition => new PartialSkeletonExistsNode(IdCounter++, condition, setter, IdCounter++,
                parent, depth),
            PartialSkeletonIsVanillaCondition => new PartialSkeletonIsVanillaNode(IdCounter++, condition, setter,
                IdCounter++, parent, depth),
            PartialSkeletonPathContainsCondition => new PartialSkeletonPathContainsNode(IdCounter++, condition, setter,
                IdCounter++, parent, depth, actorObjectManager),
            _ => null,
        };

        if (node is null)
            return null;

        var ownSize = node.GetOwnSize(this);
        AddNode(node, ownSize.X, false);
        node.SubtreeHeight = ownSize.Y;
        return node;
    }

    private bool DrawNewConditionMenu()
    {
        if (_openNewConditionMenu)
        {
            Im.Popup.Open("CreateNewCondition"u8);
            _openNewConditionMenu = false;
        }

        using var style = Im.Style.PushDefault(ImStyleDouble.WindowPadding);
        using var popup = Im.Popup.Begin("CreateNewCondition"u8);
        if (!popup)
        {
            _openNewConditionMenu = false;
            _oldNode = null;
            _newConditionSetter = null;
            return false;
        }

        var ret = false;
        ret |= AddNewConditionSelectable<SetIdNode>();
        using (var subMenu = Im.Menu.Begin("Customization"u8))
        {
            if (subMenu)
            {
                ret |= AddNewConditionSelectable<RaceNode>();
                ret |= AddNewConditionSelectable<GenderNode>();
                ret |= AddNewConditionSelectable<ClanNode>();
                ret |= AddNewConditionSelectable<FaceNode>();
                ret |= AddNewConditionSelectable<HairNode>();
                ret |= AddNewConditionSelectable<RacialFeatureNode>();
            }
        }

        using (var subMenu = Im.Menu.Begin("Models"u8))
        {
            if (subMenu)
            {
                ret |= AddNewConditionSelectable<ModelExistsNode>();
                ret |= AddNewConditionSelectable<ModelIsVanillaNode>();
                ret |= AddNewConditionSelectable<ModelPathContainsNode>();
                ret |= AddNewConditionSelectable<ModelAttributeNode>();
                ret |= AddNewConditionSelectable<ModelShapeNode>();
            }
        }

        using (var subMenu = Im.Menu.Begin("Skeletons"u8))
        {
            if (subMenu)
            {
                ret |= AddNewConditionSelectable<PartialSkeletonExistsNode>();
                ret |= AddNewConditionSelectable<PartialSkeletonIsVanillaNode>();
                ret |= AddNewConditionSelectable<PartialSkeletonPathContainsNode>();
            }
        }

        if (ret)
            Dirty |= IManagedCache.DirtyFlags.Custom;

        return ret;
    }

    private bool AddNewConditionSelectable<T>() where T : ArmatureLeafNode, IUserCreatable
    {
        var isOld = _oldNode is T;
        if (!Im.Selectable(T.TypeTitle, isOld) || isOld)
            return false;

        CustomizePlus.Logger.Information($"Calling condition setter");
        _newConditionSetter!(T.CreateNewCondition());
        return true;
    }

    private static bool SlotCombo(ReadOnlySpan<byte> label, ref int slotIndex, ModelCombinedSlots allowedSlots)
    {
        var selectedSlot = (ModelCombinedSlots)(1 << slotIndex);
        using var combo = Im.Combo.Begin(label, selectedSlot.ToNameU8());
        if (!combo)
            return false;

        var ret = false;
        while (allowedSlots is not 0)
        {
            var slot = allowedSlots.First;
            if (Im.Selectable(slot.ToNameU8(), slot == selectedSlot) && slot != selectedSlot)
            {
                slotIndex = BitOperations.TrailingZeroCount((ulong)slot);
                ret = true;
            }

            allowedSlots = allowedSlots.ExceptFirst;
        }

        return ret;
    }

    private static bool PartialSkeletonIndexCombo(ReadOnlySpan<byte> label, ref int partialSkeletonIndex)
    {
        using var combo = Im.Combo.Begin(label, GetPartialSkeletonName(partialSkeletonIndex));
        if (!combo)
            return false;

        var ret = false;
        for (var i = 0; i < 5; ++i)
        {
            if (Im.Selectable(GetPartialSkeletonName(i), i == partialSkeletonIndex) && i != partialSkeletonIndex)
            {
                partialSkeletonIndex = i;
                ret = true;
            }
        }

        return ret;
    }

    private static ReadOnlySpan<byte> GetPartialSkeletonName(int index)
        => index switch
        {
            0 => "Base"u8,
            1 => "Face"u8,
            2 => "Hair"u8,
            3 => "Head"u8,
            4 => "Body"u8,
            _ => ""u8,
        };

    private static IEnumerable<Pointer<ModelResourceHandle>> EnumerateModelResourceHandles(
        ActorObjectManager actorObjectManager, Profile profile, int slotIndex)
    {
        if (slotIndex < 0)
            yield break;

        foreach (var model in ProfileManager.EnumerateActorModels(actorObjectManager, profile))
        {
            var modelRH = GetModelResourceHandle(model, slotIndex);
            if (modelRH.AsNint is 0)
                continue;

            yield return modelRH;
        }
    }

    private static IEnumerable<Pointer<SkeletonResourceHandle>> EnumerateSkeletonResourceHandles(
        ActorObjectManager actorObjectManager, Profile profile, int slotIndex)
    {
        if (slotIndex < 0)
            yield break;

        foreach (var model in ProfileManager.EnumerateActorModels(actorObjectManager, profile))
        {
            var skeletonRH = GetSkeletonResourceHandle(model, slotIndex);
            if (skeletonRH.AsNint is 0)
                continue;

            yield return skeletonRH;
        }
    }

    private static unsafe Pointer<ModelResourceHandle> GetModelResourceHandle(Model model, int slotIndex)
    {
        var character = model.AsCharacterBase;
        if (slotIndex >= character->SlotCount)
            return null;

        var renderModel = character->Models[slotIndex];
        return renderModel is null ? null : renderModel->ModelResourceHandle;
    }

    private static unsafe Pointer<SkeletonResourceHandle> GetSkeletonResourceHandle(Model model, int skeletonIndex)
    {
        var character = model.AsCharacterBase;
        var skeleton = character->Skeleton;
        if (skeleton is null || skeletonIndex >= skeleton->PartialSkeletonCount)
            return null;

        return skeleton->PartialSkeletons[skeletonIndex].SkeletonResourceHandle;
    }

    private abstract class ArmatureLeafNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth) : CustomNode(id, condition, setter, output, parent, depth)
    {
        protected abstract ReadOnlySpan<byte> Title { get; }

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => drawerCache.ConstantNodeSize with { X = drawerCache.ButtonSize.X * 10 };

        public override bool DrawContent(ConditionDrawerCache<ArmatureContext> drawerCache, ImSharp.ImNodes.Node node)
        {
            var actualSize = GetActualSize(drawerCache);
            DrawOutputConnector(node, actualSize, Output);

            using (node.TitleBar())
            {
                ImEx.TextFramed(Title, actualSize with { Y = drawerCache.ButtonSize.Y }, Rgba32.Transparent);
            }

            var ret = false;
            var nodeBorderThickness = ImNodes.Style.NodeBorderThickness;
            var conditionInfoSize = new Vector2(actualSize.X - (nodeBorderThickness * 2.0f),
                actualSize.Y - (drawerCache.ButtonSize.Y * 2.0f));
            if (conditionInfoSize is { X: >= 0.0f, Y: >= 0.0f })
            {
                using var style = new Im.StyleDisposable();
                style.Push(ImStyleSingle.ChildRounding, 0.0f);
                style.PushY(ImStyleDouble.ItemSpacing, 0.0f);
                style.PushDefault(ImStyleDouble.FramePadding);
                style.Push(ImStyleDouble.WindowPadding, Im.Style.FramePadding);
                Im.Cursor.X += nodeBorderThickness;
                using var child = Im.Child.Begin("ConditionInfo"u8, conditionInfoSize,
                    flags: WindowFlags.AlwaysUseWindowPadding);
                if (child)
                {
                    using var style2 = new Im.StyleDisposable();
                    style2.PushDefault(ImStyleSingle.ChildRounding);
                    style2.PushDefault(ImStyleDouble.ItemSpacing);
                    ret |= DrawConditionInfo(drawerCache);
                }
            }

            var buttonSize = new Vector2(MathF.Round(actualSize.X / (Parent is ParentConditionType.Not ? 4 : 5)),
                drawerCache.ButtonSize.Y - nodeBorderThickness);
            Im.Cursor.X += nodeBorderThickness;
            return ret | DefaultButtons(drawerCache, node, buttonSize);
        }

        protected abstract bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache);

        private bool AddChangeTypeButton(ConditionDrawerCache<ArmatureContext> drawerCache,
            ImSharp.ImNodes.Node node, Vector2 buttonSize, Corners corners = Corners.None)
        {
            if (drawerCache is not ArmatureConditionCache cache)
                return false;

            if (!ImEx.Icon.ButtonCorners(FontAwesomeIcon.Shapes.Icon(), corners,
                    "Replace this with another type of condition."u8, false, buttonSize))
                return false;

            cache._oldNode = this;
            return cache.CreateNewCondition(Setter);
        }

        public override bool DefaultButtons(ConditionDrawerCache<ArmatureContext> drawerCache,
            ImSharp.ImNodes.Node node, Vector2 buttonSize)
        {
            var reducedSize = buttonSize with { X = buttonSize.X - ImNodes.Style.NodeBorderThickness };
            var ret = DeleteConditionButton(drawerCache, false, reducedSize);
            Im.Line.NoSpacing();
            ret |= AddAndButton(drawerCache, node, buttonSize);
            Im.Line.NoSpacing();
            ret |= AddOrButton(drawerCache, node, buttonSize);
            ret |= NegateButton(drawerCache, Condition, buttonSize, Corners.None);
            Im.Line.NoSpacing();
            ret |= AddChangeTypeButton(drawerCache, node, reducedSize, Corners.BottomRight);

            return ret;
        }
    }

    private abstract class ArmatureLeafNodeWithSuggestions(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth,
        ActorObjectManager actorObjectManager)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth)
    {
        private bool _suggestionsValid = false;
        private List<StringU8> _suggestions = [];

        protected virtual IEqualityComparer<StringU8> SuggestionComparer
            => StringU8Comparer.Ordinal;

        protected bool DrawStringField(ReadOnlySpan<byte> label, ref StringU8 value, ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            var ret = false;
            Im.Cursor.FrameAlign();
            Im.Text(label);
            Im.Line.SameInner();
            Im.Item.SetNextWidth(Im.ContentRegion.Available.X - Im.Style.FrameHeight);
            ret |= Im.Input.Text("###String"u8, ref value);

            Im.Line.NoSpacing();
            using var suggestCombo = Im.Combo.Begin("###StringSuggest"u8, StringU8.Empty,
                ComboFlags.NoPreview | ComboFlags.PopupAlignLeft);
            if (suggestCombo)
            {
                if (!_suggestionsValid)
                {
                    var suggestions = new HashSet<StringU8>(SuggestionComparer);
                    PopulateSuggestions(suggestions, actorObjectManager, drawerCache.Context.Profile);
                    suggestions.Remove(StringU8.Null);
                    suggestions.Remove(StringU8.Empty);
                    foreach (var suggestion in suggestions.Order())
                        _suggestions.Add(suggestion);
                    _suggestionsValid = true;
                }

                foreach (var suggestion in _suggestions)
                {
                    if (Im.Selectable(suggestion, suggestion == value) && suggestion != value)
                    {
                        value = suggestion;
                        ret = true;
                    }
                }
            }
            else if (_suggestionsValid)
            {
                _suggestionsValid = false;
                _suggestions.Clear();
            }

            return ret;
        }

        protected abstract void PopulateSuggestions(HashSet<StringU8> suggestions,
            ActorObjectManager actorObjectManager, Profile profile);
    }

    private interface IUserCreatable
    {
        static abstract ReadOnlySpan<byte> TypeTitle { get; }

        static abstract ICondition<ArmatureContext> CreateNewCondition();
    }
}
