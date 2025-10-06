using System.Globalization;
using System.Xml.Serialization;

namespace TestSolid.Models
{
    [XmlRoot(ElementName = "Valute")]
    public class Currency
    {
        [XmlElement(ElementName = "NumCode")]
        public string NumCode { get; set; }

        [XmlElement(ElementName = "CharCode")]
        public string CharCode { get; set; }

        [XmlElement(ElementName = "Nominal")]
        public int Nominal { get; set; }

        [XmlElement(ElementName = "Name")]
        public string Name { get; set; }

        [XmlElement(ElementName = "Value")]
        public string ValueString { get; set; }

        [XmlIgnore]
        public decimal Value
        {
            get
            {
                try
                {
                    if (string.IsNullOrEmpty(ValueString))
                        return 0;

                    var normalizedValue = ValueString
                        .Replace(",", ".")
                        .Replace(" ", "")
                        .Trim();

                    return decimal.Parse(normalizedValue, CultureInfo.InvariantCulture);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка парсинга значения '{ValueString}': {ex.Message}");
                    throw new FormatException($"Ошибка парсинга значения '{ValueString}' в число.");
                }
            }
        }

        [XmlAttribute(AttributeName = "ID")]
        public string ID { get; set; }
    }

    [XmlRoot(ElementName = "ValCurs")]
    public class ValCurs
    {
        [XmlElement(ElementName = "Valute")]
        public List<Currency> Currencies { get; set; }

        [XmlAttribute(AttributeName = "Date")]
        public string Date { get; set; }

        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; }
    }
}