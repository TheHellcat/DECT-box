using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

public enum SetDectSubscriptionModeRequestMode
{
    [XmlEnum("Configured")]
    Configured,

    [XmlEnum("Wildcard")]
    Wildcard,

    [XmlEnum("Off")]
    Off
}
