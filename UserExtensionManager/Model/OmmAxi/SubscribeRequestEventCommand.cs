using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

public enum SubscribeRequestEventCommand
{
    [XmlEnum("On")]
    On,

    [XmlEnum("Off")]
    Off
}
