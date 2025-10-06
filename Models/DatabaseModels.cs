namespace TestSolid.Models
{
    public class CurrencyDb
    {
        public int CurrencyID { get; set; }
        public string ID { get; set; }
        public string NumCode { get; set; }
        public string CharCode { get; set; }
    }

    public class RateDb
    {
        public int RateID { get; set; }
        public int CurrencyID { get; set; }
        public DateTime Date { get; set; }
        public int Nominal { get; set; }
        public decimal Value { get; set; }
    }

    public class CurrencyRate
    {
        public string CharCode { get; set; }
        public string Name { get; set; }
        public int Nominal { get; set; }
        public decimal Value { get; set; }
        public decimal UnitValue => Value / Nominal;
    }
}