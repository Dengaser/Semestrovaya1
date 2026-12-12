using System.Text.RegularExpressions;

namespace MyHttpServer.Framework.Validation
{
    /// <summary>
    /// Серверная проверка значений формы по правилам из <see cref="FieldAttribute"/>.
    /// Возвращает сообщения об ошибках по именам полей — пустой словарь означает, что всё верно.
    /// </summary>
    public static class FieldValidator
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

        public static Dictionary<string, string> Validate(
            IEnumerable<FieldMeta> fields,
            Func<string, string?> getValue,
            IReadOnlyDictionary<string, List<OptionItem>>? dynamicOptions = null)
        {
            var errors = new Dictionary<string, string>();

            foreach (FieldMeta field in fields)
            {
                string value = (getValue(field.Name) ?? "").Trim();
                string? error = ValidateOne(field, value, dynamicOptions);

                if (error != null)
                {
                    errors[field.Name] = error;
                }
            }

            return errors;
        }

        private static string? ValidateOne(FieldMeta field, string value, IReadOnlyDictionary<string, List<OptionItem>>? dynamicOptions)
        {
            FieldAttribute rule = field.Attribute;

            if (field.Type == FieldType.Checkbox)
            {
                return null;
            }

            // В визуальном редакторе «пустой» текст — это не только "", но и "<p><br></p>"
            if (field.Type == FieldType.Html && StripTags(value).Length == 0)
            {
                value = "";
            }

            if (value.Length == 0)
            {
                return rule.Required ? $"Поле «{field.Label}» обязательно для заполнения." : null;
            }

            if (rule.MinLength > 0 && value.Length < rule.MinLength)
            {
                return $"Поле «{field.Label}»: минимум символов — {rule.MinLength}.";
            }

            if (rule.MaxLength > 0 && value.Length > rule.MaxLength)
            {
                return $"Поле «{field.Label}»: максимум символов — {rule.MaxLength}.";
            }

            if (rule.Pattern != null && !IsMatch(value, rule.Pattern))
            {
                return rule.PatternMessage ?? $"Поле «{field.Label}» заполнено в неверном формате.";
            }

            if (field.Type == FieldType.Number)
            {
                if (!int.TryParse(value, out int number))
                {
                    return $"Поле «{field.Label}» должно быть целым числом.";
                }

                if (number < rule.Min || number > rule.Max)
                {
                    string upper = rule.Max == int.MaxValue ? "" : $" и не больше {rule.Max}";
                    return $"Поле «{field.Label}»: значение должно быть не меньше {rule.Min}{upper}.";
                }
            }

            if (field.Type == FieldType.Select)
            {
                List<OptionItem> options = field.StaticOptions();

                if (rule.OptionsSource != null && dynamicOptions != null && dynamicOptions.TryGetValue(rule.OptionsSource, out var fromDb))
                {
                    options = fromDb;
                }

                if (!options.Any(o => o.Value == value))
                {
                    return $"Поле «{field.Label}»: выберите значение из списка.";
                }
            }

            return null;
        }

        private static string StripTags(string html) =>
            Regex.Replace(html, "<[^>]*>|&nbsp;", " ").Trim();

        /// <summary>Проверка по регулярному выражению; слишком долгое выражение считается несовпадением.</summary>
        public static bool IsMatch(string value, string pattern)
        {
            try
            {
                return Regex.IsMatch(value, pattern, RegexOptions.None, RegexTimeout);
            }
            catch (RegexMatchTimeoutException)
            {
                return false;
            }
        }
    }
}
