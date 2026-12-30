using System.Text.Json;
using CustomizePlus.Armatures.Conditions;
using CustomizePlus.Core.Data;
using CustomizePlus.Core.Extensions;
using CustomizePlus.Profiles.Data;
using CustomizePlus.Profiles.Events;
using CustomizePlus.Templates.Data;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Interface.ImGuiNotification;
using Penumbra.GameData.Actors;
using Penumbra.GameData.Interop;
using Penumbra.GameData.Structs;
using Penumbra.String;

namespace CustomizePlus.Profiles;

public partial class ProfileManager : IDisposable
{
    public void LoadProfiles()
    {
        _logger.Information("Loading profiles...");

        _logger.Debug("[LoadProfiles] Awaiting reverse name dicts...");
        _reverseNameDicts.Awaiter.Wait();

        _logger.Debug("[LoadProfiles] Started profile loading...");

        //todo: hot reload was not tested
        //save temp profiles
        var temporaryProfiles = Profiles.Where(x => x.IsTemporary).ToList();

        Profiles.Clear();
        List<(Profile, string)> invalidNames = new();
        foreach (var filename in _saveService.FileNames.Profiles()) //todo: 26/09/08 this is not in line with glamourer implementation, see DesignManager in glamourer.
        {
            _logger.Debug($"Reading profile {filename}");

            try
            {
                var bytes = JsonFunctions.ReadUtf8Bytes(filename, out _);
                var reader = new Utf8JsonReader(bytes.Span, JsonFunctions.ReaderOptions);
                if (!reader.Read())
                    throw new Exception("Premature end of file");
                if (reader.TokenType is not JsonTokenType.StartObject)
                    throw new Exception("Expected the root element to be a JSON object");
                var profile = LoadIndividualProfile(ref reader);
                if (profile.UniqueId.ToString() != Path.GetFileNameWithoutExtension(filename))
                    invalidNames.Add((profile, filename));
                if (Profiles.Any(f => f.UniqueId == profile.UniqueId))
                    throw new Exception($"ID {profile.UniqueId} was not unique.");

                profile.Index = Profiles.Count;

                Profiles.Add(profile);
            }
            catch (Exception ex)
            {
                _logger.Error($"Could not load profile, skipped:\n{ex}");
                //++skipped;
            }
        }

        foreach (var profile in Profiles)
        {
            if (_configuration.DefaultProfile == profile.UniqueId)
                DefaultProfile = profile;

            if (_configuration.DefaultLocalPlayerProfile == profile.UniqueId)
                DefaultLocalPlayerProfile = profile;
        }

        //insert temp profiles back into profile list
        if (temporaryProfiles.Count > 0)
            Profiles.AddRange(temporaryProfiles);

        var failed = MoveInvalidNames(invalidNames);
        if (invalidNames.Count > 0)
            _logger.Information(
                $"Moved {invalidNames.Count - failed} profiles to correct names.{(failed > 0 ? $" Failed to move {failed} profiles to correct names." : string.Empty)}");

        _logger.Information("Profiles load complete");
        _event.Invoke(new ProfileChanged.Arguments(ProfileChanged.Type.ReloadedAll, null, null));
    }

    private Profile LoadIndividualProfile(ref Utf8JsonReader reader)
    {
        var obj = reader.CreateObjectLimit();
        reader.TryPeekNumberProperty("Version"u8, out var version);
        return version switch
        {
            //Ignore everything below v4
            4 => LoadV4(ref reader, obj),
            5 or 6 => LoadV6(ref reader, obj),
            7 => LoadV7(ref reader, obj),
            _ => throw new Exception("The profile to be loaded has no valid Version."),
        };
    }

    private Profile LoadV4(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var profile = new Profile();
        var state = new ProfileV4V5ParseState();
        string? characterName = null;
        var upgraded = false;

        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("CharacterName"u8))
            {
                characterName = reader.GetString()?.Trim() ??
                                throw new ArgumentNullException("CharacterName");
                upgraded = ProcessV4CharacterName(profile, characterName);
                continue;
            }

            if (ProcessProfileV4V5Property(profile, ref reader, ref state))
                continue;

            reader.Skip();
        }

        state.Finish(profile);
        if (characterName is null)
            throw new ArgumentNullException("CharacterName");

        if (upgraded) {
            _logger.Debug($"Upgraded profile \"{profile.Name}\" to V5: {characterName} -> {profile.Characters[0]}. Save queued.");
            _saveService.QueueSave(profile);
        }

        return profile;
    }

    private bool ProcessV4CharacterName(Profile profile, string? characterName)
    {
        if (string.IsNullOrWhiteSpace(characterName))
            return false;

        var nameWordsCnt = characterName.Split(' ').Length;

        //companions come first because they seem to have duplicate entries in NPC dicts
        if (_reverseNameDicts.TryGetID(ObjectKind.Companion, characterName, out var id))
        {
            var currentPlayer = _actorManager.GetCurrentPlayer();
            profile.Characters.Add(_actorManager.CreateOwned(currentPlayer.PlayerName, currentPlayer.HomeWorld, ObjectKind.Companion, new NpcId(id)));
        }
        else if (_reverseNameDicts.TryGetID(ObjectKind.Mount, characterName, out id))
        {
            var currentPlayer = _actorManager.GetCurrentPlayer();
            profile.Characters.Add(_actorManager.CreateOwned(currentPlayer.PlayerName, currentPlayer.HomeWorld, ObjectKind.Mount, new NpcId(id)));
        }
        else if (_reverseNameDicts.TryGetID(ObjectKind.EventNpc, characterName, out id))
            profile.Characters.Add(_actorManager.CreateNpc(ObjectKind.EventNpc, new NpcId(id)));
        else if (_reverseNameDicts.TryGetID(ObjectKind.BattleNpc, characterName, out id))
            profile.Characters.Add(_actorManager.CreateNpc(ObjectKind.BattleNpc, new NpcId(id)));
        else if (nameWordsCnt == 2) //players come last
            profile.Characters.Add(_actorManager.CreatePlayer(ByteString.FromStringUnsafe(characterName, false), WorldId.AnyWorld));
        else
        {
            _logger.Warning($"Unable to automatically migrate \"{profile.Name}\" to V5, unknown character name: {characterName}");
            _messageService.NotificationMessage($"Unable to detect character type for profile \"{profile.Name}\", please set character for this profile manually.", Dalamud.Interface.ImGuiNotification.NotificationType.Error);
        }

        return profile.Characters.Count > 0;
    }

    #region Profile V7 deserialization layer

    private Profile LoadV7(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var profile = new Profile();
        var state = new ProfileV7ParseState();

        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (ProcessProfileV7Property(profile, ref reader, ref state))
                continue;

            reader.Skip();
        }

        state.Finish(profile);

        return profile;
    }

    private bool ProcessProfileV7Property(Profile profile, ref Utf8JsonReader reader, ref ProfileV7ParseState state)
    {
        if (reader.CheckProperty("Source"u8))
        {
            state.FoundSource = true;
            profile.Source = (DataSource)reader.GetInt32();
            return true;
        }

        return ProcessProfileV6Property(profile, ref reader, ref state.Previous);
    }

    private ref struct ProfileV7ParseState
    {
        public ProfileV6ParseState Previous;
        public bool FoundSource;

        public void Finish(Profile profile)
        {
            Previous.Finish(profile);

            if (!FoundSource)
                throw new ArgumentNullException("Source");
        }
    }

    #endregion

    #region Profile V6 deserialization layer

    private Profile LoadV6(ref Utf8JsonReader reader, Utf8JsonObjectLimit obj)
    {
        var profile = new Profile();
        var state = new ProfileV6ParseState();

        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (ProcessProfileV6Property(profile, ref reader, ref state))
                continue;

            reader.Skip();
        }

        state.Finish(profile);

        return profile;
    }

    private bool ProcessProfileV6Property(Profile profile, ref Utf8JsonReader reader, ref ProfileV6ParseState state)
    {
        if (reader.CheckProperty("Priority"u8))
        {
            state.FoundPriority = true;
            profile.Priority = reader.GetInt32();
            return true;
        }

        if (reader.CheckProperty("Characters"u8))
        {
            if (reader.TokenType is not JsonTokenType.StartArray)
                reader.Skip();
            ReadProfileCharacters(profile, ref reader);
            return true;
        }

        return ProcessProfileV4V5Property(profile, ref reader, ref state.Previous);
    }

    private void ReadProfileCharacters(Profile profile, ref Utf8JsonReader reader)
    {
        var obj = reader.CreateObjectLimit();
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.StartObject)
            {
                //todo: warning

                reader.Skip();
                continue;
            }

            var character = _actorManager.FromJson(JsonElement.ParseValue(ref reader));

            if (!character.IsValid)
            {
                //todo: warning
                continue;
            }

            profile.Characters.Add(character);
        }
    }

    private ref struct ProfileV6ParseState
    {
        public ProfileV4V5ParseState Previous;
        public bool FoundPriority;

        public void Finish(Profile profile)
        {
            Previous.Finish(profile);

            if (!FoundPriority)
                throw new ArgumentNullException("Priority");
        }
    }

    #endregion

    #region Profile V4/V5 deserialization layer

    //V4 and V5 are mostly the same, so common loading logic is here
    private bool ProcessProfileV4V5Property(Profile profile, ref Utf8JsonReader reader, ref ProfileV4V5ParseState state)
    {
        if (reader.CheckProperty("CreationDate"u8))
        {
            state.FoundCreationDate = true;
            profile.CreationDate = reader.GetDateTimeOffset();
            return true;
        }

        if (reader.CheckProperty("UniqueId"u8))
        {
            state.FoundUniqueId = true;
            profile.UniqueId = reader.GetGuid();
            return true;
        }

        if (reader.CheckProperty("Name"u8))
        {
            state.FoundName = true;
            profile.Name = reader.GetString() ?? throw new ArgumentNullException("Name");
            return true;
        }

        if (reader.CheckProperty("Enabled"u8))
        {
            state.FoundEnabled = true;
            profile.Enabled = reader.GetBoolean();
            return true;
        }

        if (reader.CheckProperty("ModifiedDate"u8))
        {
            // If this is explicitly null, for backwards compatibility with the Newtonsoft-based reader,
            // just pretend it isn't there, so Finish will set ModifiedDate = CreationDate.
            if (reader.TokenType is not JsonTokenType.Null)
            {
                state.FoundModifiedDate = true;
                profile.ModifiedDate = reader.GetDateTimeOffset();
            }

            return true;
        }

        if (reader.CheckProperty("IsWriteProtected"u8))
        {
            if (reader.TokenType is not JsonTokenType.Null)
                profile.IsWriteProtected = reader.GetBoolean();

            return true;
        }

        if (reader.ReadFileSystemPath(profile.Path))
            return true;

        if (reader.CheckProperty("Templates"u8))
        {
            if (reader.TokenType is not JsonTokenType.StartArray)
                reader.Skip();
            ReadProfileTemplates(profile, ref reader);
            return true;
        }

        return false;
    }

    private void ReadProfileTemplates(Profile profile, ref Utf8JsonReader reader)
    {
        var obj = reader.CreateObjectLimit();
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.StartObject)
            {
                CustomizePlus.Messager.NotificationMessage(
                    $"Profile {profile.Name} contains an invalid template.",
                    NotificationType.Warning);

                reader.Skip();
                continue;
            }

            if (TryReadProfileTemplate(profile, ref reader, out var profileTemplate))
                profile.Templates.Add(profileTemplate);
        }
    }

    private bool TryReadProfileTemplate(Profile profile, ref Utf8JsonReader reader, out ProfileTemplate profileTemplate)
    {
        Template? template = null;
        var templateEnabled = true;
        ICondition<ArmatureContext>? templateCondition = null;

        var obj = reader.CreateObjectLimit();
        while (obj.Read(ref reader))
        {
            if (reader.TokenType is not JsonTokenType.PropertyName)
                continue;

            if (reader.CheckProperty("TemplateId"u8))
            {
                template = _templateManager.GetTemplate(reader.GetGuid());
                continue;
            }

            if (reader.CheckProperty("Enabled"u8))
            {
                templateEnabled = reader.GetBoolean();
                continue;
            }

            if (reader.CheckProperty("Condition"u8))
            {
                if (reader.TokenType is JsonTokenType.Null)
                    templateCondition = null;
                else if (!ConditionParser.TryParse(ref reader, out templateCondition))
                {
                    CustomizePlus.Messager.NotificationMessage(
                        $"Profile {profile.Name} contains an invalid template condition.",
                        NotificationType.Warning);
                    // Still parse the rest of the ProfileTemplate, but make it unconditional.
                }

                continue;
            }
            
            reader.Skip();
        }

        if (template is null)
        {
            profileTemplate = default;
            return false;
        }
        
        profileTemplate = new ProfileTemplate(template, templateEnabled, templateCondition);
        return true;
    }

    private ref struct ProfileV4V5ParseState
    {
        public bool FoundCreationDate;
        public bool FoundUniqueId;
        public bool FoundName;
        public bool FoundEnabled;
        public bool FoundModifiedDate;

        public void Finish(Profile profile)
        {
            if (!FoundCreationDate)
                throw new ArgumentNullException("CreationDate");

            if (!FoundUniqueId)
                throw new ArgumentNullException("UniqueId");

            if (!FoundName)
                throw new ArgumentNullException("Name");

            if (!FoundEnabled)
                throw new ArgumentNullException("Enabled");

            if (!FoundModifiedDate || profile.ModifiedDate < profile.CreationDate)
                profile.ModifiedDate = profile.CreationDate;
        }
    }

    #endregion
}
