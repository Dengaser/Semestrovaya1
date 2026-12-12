using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Wiki
{
    /// <summary>Издание игры.</summary>
    public class Edition
    {
        public int Id { get; set; }

        [Field("Название", Required = true, MaxLength = 100, InList = true)]
        public string Title { get; set; } = "";

        [Field("Год выпуска", Type = FieldType.Number, Min = 1900, Max = 2100, InList = true)]
        public int? Year { get; set; }

        [Field("Издатель", Required = true, MaxLength = 80, InList = true)]
        public string Publisher { get; set; } = "";

        [Field("Описание", Type = FieldType.TextArea, Required = true, MaxLength = 1000)]
        public string Description { get; set; } = "";
    }
}
