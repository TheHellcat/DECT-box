using System.Xml.Serialization;

namespace UserExtensionManager.Model.OmmAxi;

[XmlRoot("SetDevAutoCreateResp")]
public class SetDevAutoCreateResponse
{
    [XmlAttribute("seq")]
    public int Seq { get; set; }

    [XmlAttribute("errCode")]
    public string ErrorCode { get; set; }

    [XmlAttribute("info")]
    public string Info { get; set; }

    [XmlAttribute("bad")]
    public string BadAttribute { get; set; }

    [XmlAttribute("enable")]
    public string Enabled { get; set; }
}
