using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace YTSubConverter.Shared
{
    [XmlRoot("StyleOptions")]
    public class AssStyleOptionsList
    {
        public const string FileName = "StyleOptions.xml";

        public AssStyleOptionsList()
        {
        }

        public AssStyleOptionsList(IEnumerable<AssStyleOptions> options)
        {
            Options = options.ToList();
        }

        [XmlElement("Style")]
        public List<AssStyleOptions> Options
        {
            get;
            set;
        }

        public static List<AssStyleOptions> LoadFromFile(string filePath = null)
        {
            filePath ??= GetDefaultFilePath();
            if (!File.Exists(filePath))
                return [];

            try
            {
                using Stream stream = File.Open(filePath, FileMode.Open, FileAccess.Read);
                XmlDocument doc = new();
                doc.Load(stream);
                return ParseDocument(doc);
            }
            catch
            {
                return [];
            }
        }

        public static List<AssStyleOptions> LoadFromString(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                return [];

            try
            {
                XmlDocument doc = new();
                doc.LoadXml(data);
                return ParseDocument(doc);
            }
            catch
            {
                return [];
            }
        }

        public static void SaveToFile(IEnumerable<AssStyleOptions> options, string filePath = null)
        {
            using Stream stream = File.Open(filePath ?? GetDefaultFilePath(), FileMode.Create, FileAccess.Write);
            using XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Indent = true });
            writer.WriteStartDocument();
            writer.WriteStartElement("StyleOptions");
            foreach (AssStyleOptions option in options)
            {
                writer.WriteStartElement("Style");
                if (option.Name != null)
                    writer.WriteElementString("Name", option.Name);
                writer.WriteElementString("ShadowType", option.ShadowTypesBitmask.ToString().Replace(", ", " "));
                writer.WriteElementString("IsKaraoke", option.IsKaraoke ? "true" : "false");
                WriteOptionalElement(writer, "CurrentWordTextColor", option.CurrentWordTextColorHtml);
                WriteOptionalElement(writer, "CurrentWordOutlineColor", option.CurrentWordOutlineColorHtml);
                WriteOptionalElement(writer, "CurrentWordShadowColor", option.CurrentWordShadowColorHtml);
                if (!string.IsNullOrEmpty(option.BackgroundImagePath))
                    writer.WriteElementString("BackgroundImagePath", option.BackgroundImagePath);
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        public static string GetDefaultFilePath()
        {
            return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), FileName);
        }

        private static List<AssStyleOptions> ParseDocument(XmlDocument doc)
        {
            List<AssStyleOptions> result = [];
            XmlNodeList styleNodes = doc.SelectNodes("/StyleOptions/Style");
            if (styleNodes == null)
                return result;

            foreach (XmlElement styleElem in styleNodes.OfType<XmlElement>())
            {
                AssStyleOptions option = new();
                foreach (XmlElement child in styleElem.ChildNodes.OfType<XmlElement>())
                {
                    string value = child.InnerText;
                    switch (child.LocalName)
                    {
                        case "Name":
                            option.Name = value;
                            break;

                        case "ShadowType":
                            if (!string.IsNullOrWhiteSpace(value) &&
                                Enum.TryParse(value.Replace(' ', ','), true, out AssStyleOptions.XmlShadowTypes parsedShadow))
                            {
                                option.ShadowTypesBitmask = parsedShadow;
                            }
                            break;

                        case "IsKaraoke":
                            if (bool.TryParse(value, out bool isKaraoke))
                                option.IsKaraoke = isKaraoke;
                            break;

                        case "CurrentWordTextColor":
                            if (!string.IsNullOrWhiteSpace(value))
                                option.CurrentWordTextColorHtml = value;
                            break;

                        case "CurrentWordOutlineColor":
                            if (!string.IsNullOrWhiteSpace(value))
                                option.CurrentWordOutlineColorHtml = value;
                            break;

                        case "CurrentWordShadowColor":
                            if (!string.IsNullOrWhiteSpace(value))
                                option.CurrentWordShadowColorHtml = value;
                            break;

                        case "BackgroundImagePath":
                            option.BackgroundImagePath = value;
                            break;
                    }
                }
                result.Add(option);
            }

            return result;
        }

        private static void WriteOptionalElement(XmlWriter writer, string name, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                writer.WriteStartElement(name);
                writer.WriteEndElement();
            }
            else
            {
                writer.WriteElementString(name, value);
            }
        }
    }
}
