using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi.Events;

[XmlRoot("EventDECTSubscriptionMode")]
public class EventDectSubscriptionMode
{
    [XmlAttribute("mode")]
    public string? Mode { get; set; }
}
