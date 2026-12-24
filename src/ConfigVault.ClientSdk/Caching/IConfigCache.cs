namespace ConfigVault.ClientSdk.Caching;

public interface IConfigCache
{
    void Save(IReadOnlyDictionary<string, string> values);
    Dictionary<string, string>? Load(TimeSpan maxAge);
    void Clear();
}
