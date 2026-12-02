using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace AssetBundleFrameWork.Editor
{
    public static class XmlUtility
    {
        
        //序列化读文件
        public static T Read<T>(string fileName) where T : class
        {
            FileStream  stream = null;
            if (!File.Exists(fileName))
            {
                return default(T);
            }

            try
            {
                //序列化读文件
                XmlSerializer serializer= new XmlSerializer(typeof(T));
                stream = File.OpenRead(fileName);
                XmlReader reader =XmlReader.Create(stream);
                T intance =(T)serializer.Deserialize(reader);
                stream.Close();
                return intance;
            }
            catch
            {
                if (stream != null)
                {
                    stream.Close();
                }
                return default(T);
            }

        }

    }
}