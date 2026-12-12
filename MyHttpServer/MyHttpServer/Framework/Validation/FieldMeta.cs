using System.Reflection;

namespace MyHttpServer.Framework.Validation
{
    /// <summary>Вариант выбора для Select.</summary>
    public sealed class OptionItem
    {
        public string Value { get; set; } = "";
        public string Label { get; set; } = "";
        public bool Selected { get; set; }
    }

    /// <summary>Описание поля, прочитанное из атрибута <see cref="FieldAttribute"/> свойства сущности.</summary>
    public sealed class FieldMeta
    {
        public PropertyInfo Property { get; }
        public FieldAttribute Attribute { get; }

        public string Name => Property.Name;
        public string Label => Attribute.Label;
        public FieldType Type => Attribute.Type;

        private FieldMeta(PropertyInfo property, FieldAttribute attribute)
        {
            Property = property;
            Attribute = attribute;
        }

        /// <summary>Возвращает описания всех полей типа (в порядке объявления свойств).</summary>
        public static List<FieldMeta> For(Type type)
        {
            var result = new List<FieldMeta>();

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                var attribute = property.GetCustomAttribute<FieldAttribute>();
                if (attribute != null)
                {
                    result.Add(new FieldMeta(property, attribute));
                }
            }

            return result;
        }

        /// <summary>Статические варианты Select, заданные в атрибуте.</summary>
        public List<OptionItem> StaticOptions()
        {
            if (string.IsNullOrEmpty(Attribute.Options))
            {
                return new List<OptionItem>();
            }

            return Attribute.Options
                .Split('|', StringSplitOptions.RemoveEmptyEntries)
                .Select(o => new OptionItem { Value = o, Label = o })
                .ToList();
        }
    }
}
