namespace ActiveDirGroupSearch.Core;

public sealed class ActiveDirectoryEntry
{
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _attributes;

    public ActiveDirectoryEntry(string distinguishedName, IReadOnlyDictionary<string, IReadOnlyList<string>> attributes)
    {
        DistinguishedName = distinguishedName;
        _attributes = new Dictionary<string, IReadOnlyList<string>>(attributes, StringComparer.OrdinalIgnoreCase);
    }

    public string DistinguishedName { get; }

    public string? GetSingleValue(string attributeName)
    {
        if (string.IsNullOrWhiteSpace(attributeName))
        {
            return null;
        }

        return _attributes.TryGetValue(attributeName, out var values) ? values.FirstOrDefault() : null;
    }

    public IReadOnlyList<string> GetValues(string attributeName)
    {
        if (string.IsNullOrWhiteSpace(attributeName))
        {
            return [];
        }

        return _attributes.TryGetValue(attributeName, out var values) ? values : [];
    }
}
