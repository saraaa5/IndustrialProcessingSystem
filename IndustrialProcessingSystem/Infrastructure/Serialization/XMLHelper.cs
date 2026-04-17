using System.Xml.Serialization;

namespace IndustrialProcessingSystem.Infrastructure.Serialization
{
    public class XMLHelper
    {
        public static void SaveToXml<T>(T data, string filePath)
        {
            if (data == null)
            {
                throw new ArgumentNullException("data is null");
            }
            XmlSerializer serializer = new XmlSerializer(typeof(T));
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                serializer.Serialize(writer, data);
            }
        }
    }
}
