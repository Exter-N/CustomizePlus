using CustomizePlus.Core.Helpers;
using CustomizePlus.Profiles;
using CustomizePlus.Profiles.Data;
using System;
using Penumbra.GameData.Interop;

namespace CustomizePlus.UI.Windows.MainWindow.Tabs.Profiles.Controls;

public sealed class ExportProfileButton(ProfileFileSystem fileSystem, PopupSystem popupSystem, ActorObjectManager actorObjectManager) : BaseIconButton<AwesomeIcon>
{
    public override bool IsVisible
        => fileSystem.Selection.Selection is not null;

    public override bool Enabled
    {
        get
        {
            var profile = (Profile)fileSystem.Selection.Selection!.Value;
            return profile.Templates.All(static template => template.Condition is null) ||
                   ProfileManager.EnumerateActorModels(actorObjectManager, profile).Count() is 1;
        }
    }

    public override AwesomeIcon Icon
        => LunaStyle.ToClipboardIcon;

    public override bool HasTooltip
        => true;

    public override void DrawTooltip()
        => Im.Text(Enabled
            ? "Copy the current profile combined into one template to your clipboard."u8
            : "The current profile uses conditions, and cannot currently be unambiguously combined into one template."u8);

    public override void OnClick()
    {
        var profile = (Profile)fileSystem.Selection.Selection!.Value;
        var model = ProfileManager.EnumerateActorModels(actorObjectManager, profile).FirstOrDefault();

        try
        {
            var text = Base64Helper.ExportProfileToBase64(profile, model);
            Im.Clipboard.Set(text);
            popupSystem.ShowPopup(PopupSystem.Messages.ClipboardDataNotLongTerm);
        }
        catch (Exception ex)
        {
            CustomizePlus.Logger.Error($"Could not copy data from profile {profile.UniqueId} to clipboard: {ex}");
            popupSystem.ShowPopup(PopupSystem.Messages.ActionError);
        }
    }
}
