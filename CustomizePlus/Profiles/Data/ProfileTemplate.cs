using CustomizePlus.Templates.Data;
using Newtonsoft.Json.Linq;

namespace CustomizePlus.Profiles.Data;

public readonly record struct ProfileTemplate(
    Template Template,
    bool Enabled = true)
{
    public JObject JsonSerialize()
        => new JObject()
        {
            ["TemplateId"] = Template.UniqueId,
            ["Enabled"] = Enabled,
        };

    //Loading is in ProfileManager
}
