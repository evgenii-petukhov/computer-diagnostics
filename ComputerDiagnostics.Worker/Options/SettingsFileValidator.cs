using System.Reflection;
using System.Text.Json;

namespace ComputerDiagnostics.Worker.Options
{
    /// <summary>
    /// Checks a settings file against the shape of <see cref="AppSettings"/>: the configuration
    /// binder would silently ignore a misspelled section or an object replaced by a plain value.
    /// </summary>
    public static class SettingsFileValidator
    {
        private static readonly JsonDocumentOptions JsonOptions = new()
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        public static IReadOnlyList<string> Validate(string path)
        {
            if (!File.Exists(path))
            {
                return [];
            }

            var errors = new List<string>();
            var fileName = Path.GetFileName(path);

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(path), JsonOptions);
                Check(document.RootElement, typeof(AppSettings), string.Empty, errors);
            }
            catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
            {
                errors.Add(exception.Message);
            }

            return [.. errors.Select(error => $"{fileName}: {error}")];
        }

        private static void Check(JsonElement element, Type type, string path, List<string> errors)
        {
            var kind = element.ValueKind;

            if (type == typeof(bool))
            {
                if (kind is not (JsonValueKind.True or JsonValueKind.False))
                {
                    errors.Add($"'{path}' must be true or false.");
                }
            }
            else if (type == typeof(int))
            {
                if (kind != JsonValueKind.Number || !element.TryGetInt32(out _))
                {
                    errors.Add($"'{path}' must be a whole number.");
                }
            }
            else if (type == typeof(string))
            {
                if (kind is not (JsonValueKind.String or JsonValueKind.Null))
                {
                    errors.Add($"'{path}' must be a string or null.");
                }
            }
            else if (kind != JsonValueKind.Object)
            {
                errors.Add($"'{(path.Length == 0 ? "the file" : path)}' must be an object.");
            }
            else
            {
                foreach (var member in element.EnumerateObject())
                {
                    var memberPath = path.Length == 0 ? member.Name : $"{path}:{member.Name}";
                    var property = type.GetProperty(
                        member.Name,
                        BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                    if (property is null)
                    {
                        errors.Add($"'{memberPath}' is not a known setting.");
                    }
                    else
                    {
                        Check(member.Value, property.PropertyType, memberPath, errors);
                    }
                }
            }
        }
    }
}
