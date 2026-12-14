// Defines host-only aggregates whose counts, bytes, and timings cover the returned page only.
using FiddlerClassicCLI.Host.Mcp;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class SessionSummaryResult
{
    [ResourceDescription("HostSummaries.Scope")]
    public string Scope => "returned_sessions";
    public int Limit { get; set; }
    public bool NewestFirst { get; set; }
    [ResourceDescription("HostSummaries.TotalMatched")]
    public int TotalMatched { get; set; }
    public int Returned { get; set; }
    [ResourceDescription("HostSummaries.Truncated")]
    public bool Truncated => TotalMatched > Returned;
    public int? MinReturnedId { get; set; }
    public int? MaxReturnedId { get; set; }
    public int CompletedCount { get; set; }
    [ResourceDescription("HostSummaries.RequestBodyBytes")]
    public long RequestBodyBytes { get; set; }
    [ResourceDescription("HostSummaries.ResponseBodyBytes")]
    public long ResponseBodyBytes { get; set; }
    [ResourceDescription("HostSummaries.ByHost")]
    public List<SessionHostCount> ByHost { get; set; } = new();
    [ResourceDescription("HostSummaries.ByStatus")]
    public List<SessionStatusCount> ByStatus { get; set; } = new();
    [ResourceDescription("HostSummaries.DurationMilliseconds")]
    public SessionTimingDistribution DurationMilliseconds { get; set; } = new();
}

internal sealed class SessionHostCount
{
    public string Host { get; set; } = string.Empty;
    public int Count { get; set; }
}

internal sealed class SessionStatusCount
{
    public int? StatusCode { get; set; }
    public int Count { get; set; }
}

internal sealed class SessionTimingDistribution
{
    public int Count { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    [ResourceDescription("HostSummaries.Median")]
    public double? Median { get; set; }
    [ResourceDescription("HostSummaries.P95")]
    public double? P95 { get; set; }
}
