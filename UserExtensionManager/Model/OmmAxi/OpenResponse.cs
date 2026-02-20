using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

[XmlRoot("OpenResp")]
public class OpenResponse : IResponse
{
    [XmlAttribute("seq")]
    public int Seq { get; set; }

    [XmlAttribute("errCode")]
    public string ErrorCode { get; set; }

    [XmlAttribute("info")]
    public string Info { get; set; }

    [XmlAttribute("bad")]
    public string BadAttribute { get; set; }

    [XmlAttribute("maxLen")]
    public int MaxLength { get; set; }

    [XmlElement("Permission")]
    public List<OpenResponsePermission> Permissions { get; set; }

    [XmlAttribute("ommVersion")]
    public string OmmVersion { get; set; }

    [XmlAttribute("protocolVersion")]
    public int ProtocolVersion { get; set; }

    [XmlAttribute("uptime")]
    public int Uptime { get; set; }
}
