namespace UserExtensionManager.Model.OmmAxi;

using System.Xml.Serialization;

[XmlRoot("Open")]
public class Open : RequestBase
{
    [XmlAttribute("username")]
    public string Username { get; set; }

    [XmlAttribute("password")]
    public string Password { get; set; }

    public Open()
    {
        Username = "";
        Password = "";
    }

    public Open(string username, string password)
    {
        Username = username;
        Password = password;
    }
}
