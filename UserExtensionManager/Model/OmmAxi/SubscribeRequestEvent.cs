using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

public class SubscribeRequestEvent
{
    [XmlAttribute("cmd")]
    public SubscribeRequestEventCommand Cmd { get; set; } = SubscribeRequestEventCommand.On;

    [XmlAttribute("eventType")]
    public string EventType { get; set; }

    [XmlAttribute("ppn")]
    public int Ppn { get; set; } = -1;

    [XmlAttribute("uid")]
    public int Uid { get; set; } = -1;

    [XmlAttribute("rfpId")]
    public int RfpId { get; set; } = -1;

    [XmlAttribute("omm")]
    public int Omm { get; set; } = -1;
}
