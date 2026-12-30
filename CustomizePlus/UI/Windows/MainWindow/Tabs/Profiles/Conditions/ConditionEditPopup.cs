using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Profiles;
using CustomizePlus.Profiles.Data;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Conditions;

public class ConditionEditPopup(
    ProfileManager profileManager,
    ArmatureConditionCacheFactory armatureConditionCacheFactory) : ObjectEditPopup, IUiService
{
    /// <inheritdoc/>
    protected override ReadOnlySpan<byte> PopupId
        => "ConditionEdit"u8;

    public void Open(Profile profile, int templateIndex)
        => Open((profile, templateIndex));

    /// <inheritdoc/>
    protected override void DrawInternal()
    {
        if (!TryGetContext(out var context))
            return;

        using var id = Im.Id.Push(context.GetEditorHashCode());

        var cache = CacheManager.Instance.GetOrCreateCache(Im.Id.Current,
            () => armatureConditionCacheFactory.Create(in context));
        if (cache.Draw())
            context.SetRoot(context.GetRoot());
    }

    /// <inheritdoc/>
    protected override Im.PopupDisposable Begin()
        => Im.Popup.BeginResizable(PopupId);

    /// <inheritdoc/>
    protected override void PrePopup()
    {
        Im.Window.SetNextSizeConstraints(ImEx.ScaledVector(640, 640), Vector2.PositiveInfinity);
        ImStyleDouble.WindowPadding.Push(Vector2.Zero);
    }

    /// <inheritdoc/>
    protected override void PostPopup()
        => Im.StyleDisposable.PopUnsafe();

    private unsafe bool TryGetContext(out ArmatureContext context)
    {
        if (Current is not (Profile profile, int templateIndex))
        {
            context = default;
            return false;
        }

        context = new ArmatureContext(profile, templateIndex, null, null, profileManager);
        return true;
    }
}
