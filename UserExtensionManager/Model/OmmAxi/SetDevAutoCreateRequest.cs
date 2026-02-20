using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

// https://github.com/eventphone/mitel-api/blob/master/src/mitel-api/Messages/SetDevAutoCreate.cs

[XmlRoot("SetDevAutoCreate")]
public class SetDevAutoCreateRequest : RequestBase
{
    /// <summary>
    /// As string: "true" to enable auto-create, "false" to disable
    /// </summary>
    [XmlAttribute("enable")]
    public string Enable { get; set; } = "true";
}
