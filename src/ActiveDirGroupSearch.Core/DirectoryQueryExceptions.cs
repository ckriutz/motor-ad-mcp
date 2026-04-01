namespace ActiveDirGroupSearch.Core;

public sealed class ActiveDirectoryConfigurationException : Exception
{
    public ActiveDirectoryConfigurationException(string message)
        : base(message)
    {
    }
}

public sealed class DirectoryEntryNotFoundException : Exception
{
    public DirectoryEntryNotFoundException(string query)
        : base($"No Active Directory entry matched '{query}'.")
    {
    }
}

public sealed class DirectoryEntryAmbiguousException : Exception
{
    public DirectoryEntryAmbiguousException(string query, IReadOnlyList<string> matches)
        : base($"The query '{query}' matched multiple Active Directory entries: {string.Join(", ", matches)}. Use a unique user ID instead.")
    {
        Matches = matches;
    }

    public IReadOnlyList<string> Matches { get; }
}
