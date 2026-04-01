using System.DirectoryServices.Protocols;
using System.Net;
using System.Text;

namespace ActiveDirGroupSearch.Core;

public sealed class LdapActiveDirectorySearchClient : IActiveDirectorySearchClient
{
    private readonly ActiveDirectoryOptions _options;

    public LdapActiveDirectorySearchClient(ActiveDirectoryOptions options)
    {
        _options = options;
    }

    public async Task<IReadOnlyList<ActiveDirectoryEntry>> SearchAsync(
        string ldapFilter,
        IReadOnlyCollection<string> attributes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ldapFilter))
        {
            throw new ArgumentException("An LDAP filter is required.", nameof(ldapFilter));
        }

        cancellationToken.ThrowIfCancellationRequested();

        return await Task.Run(() =>
        {
            using var connection = CreateConnection();
            var request = new SearchRequest(_options.BaseDn, ldapFilter, SearchScope.Subtree, attributes.ToArray());
            var response = (SearchResponse)connection.SendRequest(request, TimeSpan.FromSeconds(_options.SearchTimeoutSeconds));

            var results = new List<ActiveDirectoryEntry>(response.Entries.Count);
            foreach (SearchResultEntry entry in response.Entries)
            {
                var attributeMap = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (DirectoryAttribute attribute in entry.Attributes.Values)
                {
                    var values = new List<string>(attribute.Count);
                    foreach (var value in attribute)
                    {
                        values.Add(value switch
                        {
                            string stringValue => stringValue,
                            byte[] bytes => Encoding.UTF8.GetString(bytes),
                            _ => value?.ToString() ?? string.Empty,
                        });
                    }

                    attributeMap[attribute.Name] = values;
                }

                results.Add(new ActiveDirectoryEntry(entry.DistinguishedName, attributeMap));
            }

            return (IReadOnlyList<ActiveDirectoryEntry>)results;
        }, cancellationToken);
    }

    private LdapConnection CreateConnection()
    {
        if (string.IsNullOrWhiteSpace(_options.Server))
        {
            throw new ActiveDirectoryConfigurationException("ActiveDirectory:Server must be configured.");
        }

        if (string.IsNullOrWhiteSpace(_options.BaseDn))
        {
            throw new ActiveDirectoryConfigurationException("ActiveDirectory:BaseDn must be configured.");
        }

        var identifier = new LdapDirectoryIdentifier(_options.Server, _options.Port);
        var connection = new LdapConnection(identifier)
        {
            AuthType = AuthType.Basic,
            Credential = new NetworkCredential(_options.BindDn, _options.BindPassword),
            Timeout = TimeSpan.FromSeconds(_options.ConnectTimeoutSeconds),
        };

        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.SecureSocketLayer = _options.UseSsl;
        connection.Bind();
        return connection;
    }
}
