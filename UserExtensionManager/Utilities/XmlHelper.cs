using System.Xml;
using System.Xml.Serialization;

namespace UserExtensionManager.Utilities;

public class XmlHelper
{
    public static string SerializeToXml(object modelObject)
    {
        XmlSerializer serializer = new XmlSerializer(modelObject.GetType());

        using (StringWriter writer = new StringWriter())
        {
            serializer.Serialize(writer, modelObject);
            return writer.ToString();
        }
    }

    public static T? DeserializeFromXml<T>(string xml)
    {
        XmlSerializer serializer = new XmlSerializer(typeof(T));

        using (StringReader reader = new StringReader(xml))
        {
            return (T?)serializer.Deserialize(reader);
        }
    }

    public static object? DeserializeFromXml(string xml, Type type)
    {
        XmlSerializer serializer = new XmlSerializer(type);

        using (StringReader reader = new StringReader(xml))
        {
            return serializer.Deserialize(reader);
        }
    }

    public static string GetRootElementName(string xml)
    {
        using (var stringReader = new StringReader(xml))
        {
            using (var xmlReader = XmlReader.Create(stringReader))
            {
                if (xmlReader.Read() && xmlReader.NodeType == XmlNodeType.Element)
                {
                    return xmlReader.Name;
                }
            }

            return null;
        }
    }

    public static bool IsEvent(string rootElementName)
    {
        return rootElementName.StartsWith("Event");
    }

    public static bool IsResponse(string rootElementName)
    {
        return rootElementName.EndsWith("Resp");
    }
}
