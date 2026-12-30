using Penumbra.GameData.Data;
using Penumbra.GameData.Structs;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public abstract class BaseItemCombo : FilterComboBase<BaseItemCombo.CacheItem>
{
    private readonly Im.StyleDisposable _style = new();
    public abstract  StringU8           Label { get; }

    protected readonly ItemData        ItemData;
    protected          EquipItem       CurrentItem;
    protected          PrimaryId       CustomSetId;
    protected          SecondaryId     CustomWeaponId;
    protected          Variant         CustomVariant;

    protected BaseItemCombo(ItemData itemData)
        : base(new ItemFilter(), ConfigData.Default with
        {
            ComputeWidth = true,
            ClearFilterOnSelection = true,
            ClearFilterOnCacheDisposal = true,
        })
    {
        AllowMouseWheel = MouseWheelType.None;
        ItemData = itemData;
    }

    public bool Draw(ReadOnlySpan<byte> preview, out EquipItem newItem, float width)
    {
        using var id = Im.Id.Push(Label);
        CurrentItem = default;
        CustomSetId = 0;
        var ret = Draw(StringU8.Empty, preview, StringU8.Empty, width, out var cache);

        if (CustomSetId.Id is not 0 && Identify(out newItem))
            return true;

        if (ret)
        {
            newItem = cache.Item;
            return true;
        }

        newItem = default;
        return false;
    }

    public bool DrawBehavior(ReadOnlySpan<byte> label, out EquipItem newItem, float width)
    {
        using var id = Im.Id.Push(label);
        CurrentItem = default;
        CustomSetId = 0;
        var ret = DrawBehavior(StringU8.Empty, width, out var cache);

        if (CustomSetId.Id is not 0 && Identify(out newItem))
            return true;

        if (ret)
        {
            newItem = cache.Item;
            return true;
        }

        newItem = default;
        return false;
    }

    protected override void PreDrawList()
    {
        _style.PushY(ImStyleDouble.ItemSpacing, 0)
            .PushY(ImStyleDouble.SelectableTextAlign, 0.5f);
    }

    protected override void PostDrawList()
        => _style.Dispose();

    public readonly struct CacheItem(EquipItem item)
    {
        public readonly EquipItem  Item  = item;
        public readonly StringPair Name  = new(item.Name);
        public readonly StringPair Model = new($"({item.ModelString})");
    }

    protected sealed class ItemFilter : PartwiseFilterBase<CacheItem>
    {
        public override bool WouldBeVisible(in CacheItem item, int globalIndex)
            => base.WouldBeVisible(in item, globalIndex) || WouldBeVisible(item.Model.Utf16);

        protected override string ToFilterString(in CacheItem item, int globalIndex)
            => item.Name.Utf16;
    }

    protected override FilterComboBaseCache<CacheItem> CreateCache()
        => new Cache(this);

    protected sealed class Cache(FilterComboBase<CacheItem> parent) : FilterComboBaseCache<CacheItem>(parent)
    {
        private static EquipItem _longestItem;

        protected override void ComputeWidth()
        {
            if (!_longestItem.Valid)
            {
                var data = ((BaseItemCombo)Parent).ItemData;
                _longestItem = data.AllItems(true).Concat(data.AllItems(false))
                    .MaxBy(i => Im.Font.CalculateSize($"{i.Item2.Name} ({i.Item2.ModelString})").X).Item2;
            }

            ComboWidth = Im.Font.CalculateSize($"{_longestItem.Name} ({_longestItem.ModelString})").X
              + Im.Style.ItemSpacing.X * 2;
        }
    }

    protected override float ItemHeight
        => Im.Style.FrameHeight;

    protected override bool DrawItem(in CacheItem item, int globalIndex, bool selected)
    {
        var ret = Im.Selectable(item.Name.Utf8, selected, SelectableFlags.None, new Vector2(0, Im.Style.FrameHeight));
        Im.Line.Same();
        using var color = ImGuiColor.Text.Push(Rgba32.Gray);
        Im.Cursor.FrameAlign();
        ImEx.TextRightAligned(item.Model.Utf8);
        return ret;
    }

    protected override void EnterPressed()
    {
        if (!Im.Io.KeyControl)
            return;

        var split = ((ItemFilter)Filter).Text.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        switch (split.Length)
        {
            case 1 when ushort.TryParse(split[0], out var setId):
                CustomSetId = setId;
                break;
            case 2 when ushort.TryParse(split[0], out var setId) && byte.TryParse(split[1], out var variant):
                CustomSetId   = setId;
                CustomVariant = variant;
                break;
            case 3 when ushort.TryParse(split[0], out var setId)
             && ushort.TryParse(split[1],         out var weaponId)
             && byte.TryParse(split[2], out var variant):
                CustomSetId    = setId;
                CustomWeaponId = weaponId;
                CustomVariant  = variant;
                break;
            default: return;
        }
    }

    protected abstract bool Identify(out EquipItem item);

    protected override bool IsSelected(CacheItem item, int globalIndex)
        => item.Item.Id == CurrentItem.Id;

    private void OnKeepItemComboFilterChanged(bool newValue, bool _)
        => ClearFilterOnSelection = !newValue;
}
