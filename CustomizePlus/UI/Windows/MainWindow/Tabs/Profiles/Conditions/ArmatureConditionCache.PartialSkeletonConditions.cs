using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Core.Extensions;
using CustomizePlus.Profiles.Data;
using ImSharp.ImNodes;
using Penumbra.GameData.Interop;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

partial class ArmatureConditionCache
{
    private sealed class PartialSkeletonExistsNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Skeleton is loaded"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 2.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new PartialSkeletonExistsCondition(DefaultPartialSkeletonIndex);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not PartialSkeletonExistsCondition skeletonExists)
                return false;

            var ret = false;
            var index = skeletonExists.SkeletonIndex;
            Im.Item.SetNextWidthFull();
            if (PartialSkeletonIndexCombo("###SkeletonIndex"u8, ref index))
            {
                skeletonExists.SkeletonIndex = index;
                ret = true;
            }

            return ret;
        }
    }

    private sealed class PartialSkeletonIsVanillaNode(
        NodeId id,
        ICondition<ArmatureContext> condition,
        Action<ICondition<ArmatureContext>?> setter,
        AttributeId output,
        ParentConditionType parent,
        byte depth)
        : ArmatureLeafNode(id, condition, setter, output, parent, depth), IUserCreatable
    {
        public static ReadOnlySpan<byte> TypeTitle
            => "Skeleton is vanilla"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(0.0f, 2.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new PartialSkeletonIsVanillaCondition(DefaultPartialSkeletonIndex);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not PartialSkeletonIsVanillaCondition skeletonIsVanilla)
                return false;

            var ret = false;
            var index = skeletonIsVanilla.SkeletonIndex;
            Im.Item.SetNextWidthFull();
            if (PartialSkeletonIndexCombo("###SkeletonIndex"u8, ref index))
            {
                skeletonIsVanilla.SkeletonIndex = index;
                ret = true;
            }

            return ret;
        }
    }

    private sealed class PartialSkeletonPathContainsNode(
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
            => "Skeleton's path contains"u8;

        protected override ReadOnlySpan<byte> Title
            => TypeTitle;

        protected override IEqualityComparer<StringU8> SuggestionComparer
            => StringU8Comparer.OrdinalIgnoreAsciiCase;

        public override Vector2 GetOwnSize(ConditionDrawerCache<ArmatureContext> drawerCache)
            => base.GetOwnSize(drawerCache) + (drawerCache.ButtonSize * new Vector2(2.0f, 4.0f));

        public static ICondition<ArmatureContext> CreateNewCondition()
            => new PartialSkeletonPathContainsCondition(DefaultPartialSkeletonIndex, StringU8.Empty, false);

        protected override bool DrawConditionInfo(ConditionDrawerCache<ArmatureContext> drawerCache)
        {
            if (Condition is not PartialSkeletonPathContainsCondition skeletonPathContains)
                return false;

            var ret = false;
            var index = skeletonPathContains.SkeletonIndex;
            Im.Item.SetNextWidthFull();
            if (PartialSkeletonIndexCombo("###SkeletonIndex"u8, ref index))
            {
                skeletonPathContains.SkeletonIndex = index;
                ret = true;
            }

            var needle = skeletonPathContains.Needle;
            if (DrawStringField("Contains:"u8, ref needle, drawerCache))
            {
                skeletonPathContains.Needle = needle;
                ret = true;
            }

            var wholeSegment = skeletonPathContains.WholeSegment;
            if (Im.Checkbox("Whole file/directory name"u8, ref wholeSegment))
            {
                skeletonPathContains.WholeSegment = wholeSegment;
                ret = true;
            }

            return ret;
        }

        protected override unsafe void PopulateSuggestions(HashSet<StringU8> suggestions,
            ActorObjectManager actorObjectManager, Profile profile)
        {
            if (Condition is not PartialSkeletonPathContainsCondition skeletonPathContains)
                return;

            foreach (var skeletonRH in EnumerateModelResourceHandles(actorObjectManager, profile,
                         skeletonPathContains.SkeletonIndex))
            {
                var fileName = skeletonRH.Value->FileName.AsSpan().StripPenumbraAdditionalData();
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
}
