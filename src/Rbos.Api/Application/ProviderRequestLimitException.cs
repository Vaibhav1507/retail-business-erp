namespace Rbos.Api.Application;

/// <summary>A provider request exceeded a documented input limit before network dispatch.</summary>
public sealed class ProviderRequestLimitException(string provider, string limitName)
    : InvalidOperationException($"{provider} request exceeds the documented {limitName} limit.")
{
    public string Provider { get; } = provider;
    public string LimitName { get; } = limitName;
}
