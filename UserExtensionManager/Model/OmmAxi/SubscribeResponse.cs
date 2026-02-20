using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

[XmlRoot("SubscribeResp")]
public class SubscribeResponse : IResponse
{
    [XmlAttribute("seq")]
    public int Seq { get; set; }

    [XmlAttribute("errCode")]
    public string ErrorCode { get; set; }

    [XmlAttribute("info")]
    public string Info { get; set; }

    [XmlAttribute("bad")]
    public string BadAttribute { get; set; }
}
