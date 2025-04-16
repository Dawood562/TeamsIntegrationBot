using System.Collections.Generic;
using Newtonsoft.Json;
namespace ZoneManager {
// Root JSON object
public class ZoneListResponse
{
    public bool Success { get; set; }
    public List<Zone>? Result { get; set; }
    [JsonProperty(PropertyName = "result_info")] 
    public ResultInfo? ResultInfo { get; set; }
}

public class ZoneInfoResponse
{
    public bool Success { get; set; }
    public Zone Result {get; set; }
}

public class ZoneSettingsResponses
{
    public List<ZoneSettingsResponse> Result { get; set; }
}

public class ZoneSettingsResponse
{
    public string Id { get; set; }
    public object? Value { get; set; }
    [JsonProperty(PropertyName = "modified_on")]
    public string? LastModified { get; set; }
    public bool Editable { get; set; }
}

// Result info object
public class ResultInfo
{
    public int Count { get; set; }
    public int Page { get; set; }
    public int PerPage { get; set; }
    public int TotalCount { get; set; }
}

// Zone object
public class Zone
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Status { get; set; }
    public string? Paused { get; set; }
    public Account? Account { get; set; }
    [JsonProperty(PropertyName = "created_on")]
    public string? CreatedOn { get; set; }
    [JsonProperty(PropertyName = "modified_on")]
    public string? LastModified { get; set; }
    public Meta? Meta { get; set; }
    [JsonProperty(PropertyName = "name_servers")]
    public List<string>? NameServers { get; set; }
    public Plan Plan { get; set; }
}

// Account object
public class Account
{
    public string? Id { get; set; }
    public string? Name { get; set; }
}

// Meta object
public class Meta
{
    public bool CdnOnly { get; set; }
    public bool DnsOnly { get; set; }
    public int PageRuleQuota { get; set; }
}

// Plan object
public class Plan
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public float? Price { get; set; }
    public string? Currency { get; set; }
    public string? Frequency { get; set; }
    public bool ExternallyManaged { get; set; }
}
}