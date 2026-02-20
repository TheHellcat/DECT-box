using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi.Events;

[XmlRoot("EventPPState")]
public class EventPpState
{
    [XmlAttribute("ppn")]
    public int Ppn { get; set; }
}
