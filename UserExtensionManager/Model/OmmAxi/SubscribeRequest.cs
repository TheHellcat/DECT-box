using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

[XmlRoot("Subscribe")]
public class SubscribeRequest : RequestBase
{
    [XmlElement("e")]
    public SubscribeRequestEvent[] Events { get; set; } = [];
}
