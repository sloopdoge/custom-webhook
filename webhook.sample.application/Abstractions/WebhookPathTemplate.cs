using System.Diagnostics.CodeAnalysis;

namespace webhook.sample.application.Abstractions;

// A webhook path such as "/customer/{barcode}?parcelLockerId={parcelLockerId}".
// Route parameters occupy a whole segment; query declarations only name values to extract.
public sealed class WebhookPathTemplate
{
    private readonly Segment[] segments;
    private readonly QueryParameter[] queryParameters;

    private WebhookPathTemplate(Segment[] segments, QueryParameter[] queryParameters)
    {
        this.segments = segments;
        this.queryParameters = queryParameters;
        var route = "/" + string.Join('/', segments.Select(x => x.IsParameter ? $"{{{x.Value}}}" : x.Value));
        Normalized = queryParameters.Length == 0
            ? route
            : route + "?" + string.Join('&', queryParameters.Select(x => $"{x.Key}={{{x.Name}}}"));
        RouteShape = "/" + string.Join('/', segments.Select(x => x.IsParameter ? "{}" : x.Value));
        Specificity = string.Concat(segments.Select(x => x.IsParameter ? '0' : '1'));
        Parameters = segments.Where(x => x.IsParameter).Select(x => new WebhookPathParameter(x.Value, false))
            .Concat(queryParameters.Select(x => new WebhookPathParameter(x.Name, true))).ToArray();
    }

    // Route parameters first, then query parameters, in declaration order.
    public IReadOnlyList<WebhookPathParameter> Parameters { get; }

    public string Normalized { get; }

    // Two templates with the same shape match exactly the same request paths.
    public string RouteShape { get; }

    // Ordinal comparison prefers a literal segment over a parameter at the first difference.
    public string Specificity { get; }

    public static WebhookPathTemplate Parse(string template)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(template);
        template = template.Trim();
        if (template.Contains('#') || template.Contains("://") || template.Contains('\\'))
            throw new ArgumentException("Вкажіть шлях без домену та фрагмента (#).");

        var queryStart = template.IndexOf('?');
        var route = (queryStart < 0 ? template : template[..queryStart]).Trim('/');
        var query = queryStart < 0 ? "" : template[(queryStart + 1)..];

        var segments = route.Length == 0 ? [] : route.Split('/').Select(ParseSegment).ToArray();
        var queryParameters = query.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(ParseQuery).ToArray();

        var names = segments.Where(x => x.IsParameter).Select(x => x.Value).Concat(queryParameters.Select(x => x.Name));
        if (names.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(x => x.Count() > 1) is { } duplicate)
            throw new ArgumentException($"Параметр '{duplicate.Key}' оголошено кілька разів.");
        if (queryParameters.GroupBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Any(x => x.Count() > 1))
            throw new ArgumentException("Query-параметри мають бути унікальними.");

        return new(segments, queryParameters);
    }

    public static bool TryParse(string template, [NotNullWhen(true)] out WebhookPathTemplate? result)
    {
        try
        {
            result = Parse(template);
            return true;
        }
        catch (ArgumentException)
        {
            result = null;
            return false;
        }
    }

    // Returns extracted values, or null when the path does not match. Missing query values are skipped.
    public IReadOnlyDictionary<string, string>? Match(string path, IReadOnlyDictionary<string, string> query)
    {
        var trimmed = path.Trim('/');
        var parts = trimmed.Length == 0 ? [] : trimmed.Split('/');
        if (parts.Length != segments.Length) return null;

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < parts.Length; i++)
        {
            var segment = segments[i];
            if (segment.IsParameter)
            {
                if (parts[i].Length == 0) return null;
                values[segment.Value] = parts[i];
            }
            else if (!string.Equals(parts[i], segment.Value, StringComparison.OrdinalIgnoreCase)) return null;
        }

        foreach (var parameter in queryParameters)
            if (query.TryGetValue(parameter.Key, out var value))
                values[parameter.Name] = value;

        return values;
    }

    private static Segment ParseSegment(string segment)
    {
        if (segment.Length == 0) throw new ArgumentException("Шлях не може містити порожніх сегментів (//).");
        if (segment.StartsWith('{') && segment.EndsWith('}'))
            return new(ValidateName(segment[1..^1]), true);
        if (segment.Contains('{') || segment.Contains('}'))
            throw new ArgumentException($"Параметр має займати весь сегмент шляху: '{segment}'.");
        return new(segment.ToLowerInvariant(), false);
    }

    private static QueryParameter ParseQuery(string part)
    {
        var separator = part.IndexOf('=');
        var key = separator < 0 ? part : part[..separator];
        var value = separator < 0 ? $"{{{part}}}" : part[(separator + 1)..];
        if (key.Length == 0 || key.Any(c => c is '{' or '}' or '=' || char.IsWhiteSpace(c)))
            throw new ArgumentException($"Некоректний query-параметр: '{part}'.");
        if (!(value.StartsWith('{') && value.EndsWith('}')))
            throw new ArgumentException($"Значення query-параметра '{key}' має бути у форматі {{назва}}.");
        return new(key, ValidateName(value[1..^1]));
    }

    private static string ValidateName(string name) =>
        name.Length > 0 && (char.IsAsciiLetter(name[0]) || name[0] == '_') &&
        name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')
            ? name
            : throw new ArgumentException(
                $"Некоректна назва параметра '{name}': латинські літери, цифри та '_', не з цифри.");

    private readonly record struct Segment(string Value, bool IsParameter);

    private readonly record struct QueryParameter(string Key, string Name);
}

public sealed record WebhookPathParameter(string Name, bool IsQuery);