namespace UserExtensionManager.Model.OmmAxi;

using System.Xml.Serialization;

public abstract class RequestBase
{
    [XmlAttribute("seq")]
    public int Seq { get; set; } = 0;

    [XmlAttribute("maxAge")]
    public uint MaxAge { get; set; } = 4294967295;

    public bool ShouldSerializeSeq()
    {
        return Seq > 0;
    }
}
