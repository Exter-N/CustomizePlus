using System.Text.Json;
using CustomizePlus.Armatures.Data;
using CustomizePlus.Core.Data;
using CustomizePlus.Core.Extensions;
using CustomizePlus.Core.Helpers;
using CustomizePlus.Core.Services;
using CustomizePlus.Profiles.Enums;
using Penumbra.GameData.Actors;

namespace CustomizePlus.Profiles.Data;

/// <summary>
///     Encapsulates the user-controlled aspects of a character profile, ie all of
///     the information that gets saved to disk by the plugin.
/// </summary>
public sealed class Profile : ISavable, IFileSystemValue<Profile>
{
    public const int Version = Constants.ProfileVersion;

    private static int _nextGlobalId;

    private readonly int _localId;

    public List<Armature> Armatures = new();

    public List<ActorIdentifier> Characters { get; set; } = new();

    public string Name { get; set; }

    public bool Enabled { get; set; }
    public DateTimeOffset CreationDate { get; set; } = DateTime.UtcNow;
    public DateTimeOffset ModifiedDate { get; set; } = DateTime.UtcNow;

    public Guid UniqueId { get; set; } = Guid.NewGuid();

    public List<ProfileTemplate> Templates { get; init; } = new();

    public bool IsWriteProtected { get; internal set; }

    public ProfileType ProfileType { get; set; }

    /// <summary>
    /// Profile priority when there are several profiles affecting same character
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Source of this profile. This is changed to User on save unless overriden.
    /// </summary>
    public DataSource Source { get; internal set; } = DataSource.User;

    /// <summary>
    /// Tells us if this profile is not persistent (ex. was made via IPC calls) and should have specific treatement like not being shown in UI, etc.
    /// WARNING, TEMPLATES FOR TEMPORARY PROFILES *ARE NOT* STORED IN TemplateManager
    /// </summary>
    public bool IsTemporary => ProfileType == ProfileType.Temporary;

    public string Incognito
        => UniqueId.ToString()[..8];

    public int Index { get; internal set; }

    public DataPath Path { get; } = new();

    public IFileSystemData<Profile>? Node { get; set; }

    string IFileSystemValue.DisplayName
        => Name;

    public Profile()
    {
        _localId = _nextGlobalId++;
    }

    /// <summary>
    /// Creates a new profile based on data from another one
    /// </summary>
    /// <param name="original"></param>
    public Profile(Profile original) : this()
    {
        Characters = original.Characters.ToList();

        foreach (var template in original.Templates)
        {
            Templates.Add(template);
        }
    }

    public override string ToString()
    {
        return $"Profile '{Name.Incognify()}' on {string.Join(',', Characters.Select(x => x.Incognito(null)))} [{UniqueId}]";
    }

    #region Serialization

    public void WriteJson(Utf8JsonWriter j)
    {
        j.WriteStartObject();
        j.WriteNumber("Version"u8, Version);
        j.WriteString("UniqueId"u8, UniqueId);
        j.WriteString("CreationDate"u8, CreationDate);
        j.WriteString("ModifiedDate"u8, ModifiedDate);
        WriteCharactersJson(j);
        j.WriteString("Name"u8, Name);
        j.WriteBoolean("Enabled"u8, Enabled);
        j.WriteBoolean("IsWriteProtected"u8, IsWriteProtected);
        j.WriteNumber("Priority"u8, Priority);
        j.WriteNumber("Source"u8, (int)Source);
        WriteTemplatesJson(j);
        j.WriteFileSystemPath(Path);
        j.WriteEndObject();
    }

    private void WriteTemplatesJson(Utf8JsonWriter j)
    {
        j.WriteStartArray("Templates"u8);
        foreach (var template in Templates)
        {
            template.WriteJson(j);
        }
        j.WriteEndArray();
    }

    private void WriteCharactersJson(Utf8JsonWriter j)
    {
        j.WriteStartArray("Characters"u8);
        foreach (var character in Characters)
        {
            j.WriteStartObject();
            j.WriteJsonProperties(character);
            j.WriteEndObject();
        }
        j.WriteEndArray();
    }

    #endregion

    //Loading is in ProfileManager

    #region ISavable

    public string ToFilePath(FilenameService fileNames)
        => fileNames.ProfileFile(this);

    public void Save(Stream stream)
    {
        //saving of temporary profiles is not allowed
        if (IsTemporary)
            return;

        using var j = new Utf8JsonWriter(stream, JsonFunctions.WriterOptions);
        WriteJson(j);
    }

    public string LogName(string fileName)
        => System.IO.Path.GetFileNameWithoutExtension(fileName);

    #endregion

    public string Identifier
        => UniqueId.ToString();
}