using MyHttpServer.Framework.Validation;

namespace MyHttpServer.Models.Views
{
    public class AdminSectionItem
    {
        public string Key { get; set; } = "";
        public string Title { get; set; } = "";
        public int Count { get; set; }
        public string Href { get; set; } = "";
    }

    public class AdminDashboardModel : PageModel
    {
        public List<AdminSectionItem> Sections { get; set; } = new();
    }

    public class AdminRow
    {
        public int Id { get; set; }
        public List<string> Cells { get; set; } = new();
    }

    public class AdminListModel : PageModel
    {
        public string Key { get; set; } = "";
        public string Heading { get; set; } = "";
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public List<string> Columns { get; set; } = new();
        public List<AdminRow> Rows { get; set; } = new();
        public string Notice { get; set; } = "";
    }

    /// <summary>Поле универсальной формы админки: все флаги нужны шаблону, у которого нет оператора switch.</summary>
    public class FormField
    {
        public string Name { get; set; } = "";
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
        public string Hint { get; set; } = "";
        public string Error { get; set; } = "";
        public bool Required { get; set; }
        public int MaxLength { get; set; }
        public int MinLength { get; set; }
        public string Pattern { get; set; } = "";
        public string PatternMessage { get; set; } = "";
        public bool ReadOnly { get; set; }
        public bool IsText { get; set; }
        public bool IsTextArea { get; set; }
        public bool IsHtml { get; set; }
        public bool IsNumber { get; set; }
        public bool IsCheckbox { get; set; }
        public bool IsSelect { get; set; }
        public bool IsImage { get; set; }
        public bool Checked { get; set; }
        public string Min { get; set; } = "";
        public string Max { get; set; } = "";
        public List<OptionItem> Options { get; set; } = new();
    }

    public class AdminFormModel : PageModel
    {
        public string Key { get; set; } = "";
        public string Heading { get; set; } = "";
        public int Id { get; set; }
        public bool IsNew { get; set; }
        public List<FormField> Fields { get; set; } = new();
        public List<string> Errors { get; set; } = new();
    }
}
