using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

[XmlRoot("SetDECTSubscriptionMode")]
public class SetDectSubscriptionModeRequest : RequestBase
{
    [XmlAttribute("mode")]
    public SetDectSubscriptionModeRequestMode Mode { get; set; } = SetDectSubscriptionModeRequestMode.Configured;

    [XmlAttribute("timeout")]
    public int Timeout { get; set; } = 0;

    public bool ShouldSerializeTimeout()
    {
        return Timeout > 0;
    }
}
