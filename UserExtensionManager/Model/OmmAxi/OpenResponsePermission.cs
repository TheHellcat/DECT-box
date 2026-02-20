using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

public class OpenResponsePermission
{
    [XmlAttribute("name")]
    public string? Name { get; set; }
}
