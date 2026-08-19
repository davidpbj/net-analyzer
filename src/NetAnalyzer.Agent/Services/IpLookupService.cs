using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NetAnalyzer.Agent.Services;

public sealed class IpLookupService
{
    private readonly ConcurrentDictionary<string, IpInfo> _cache = new();
    private readonly HttpClient _httpClient;
    private readonly ILogger<IpLookupService> _logger;
    private readonly SemaphoreSlim _rateLimiter = new(1, 1);
    private DateTime _lastRequest = DateTime.MinValue;
    private const int RateLimitMs = 1500; // ~40 req/min (limit is 45)

    public IpLookupService(ILogger<IpLookupService> logger)
    {
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
    }

    public async Task<IpInfo> LookupAsync(string ip)
    {
        // Return cached result
        if (_cache.TryGetValue(ip, out var cached))
            return cached;

        // Check for private/reserved IPs
        if (IsPrivateOrReserved(ip))
        {
            var privateInfo = new IpInfo
            {
                Ip = ip,
                Hostname = "(local network)",
                Country = "Local",
                CountryCode = "",
                City = "",
                Region = "",
                Isp = "Private Network",
                Org = "Private Network",
                AsNumber = "",
                IsPrivate = true
            };
            _cache[ip] = privateInfo;
            return privateInfo;
        }

        // Rate-limit API calls
        await _rateLimiter.WaitAsync();
        try
        {
            // Double-check cache after acquiring lock
            if (_cache.TryGetValue(ip, out cached))
                return cached;

            var elapsed = (DateTime.UtcNow - _lastRequest).TotalMilliseconds;
            if (elapsed < RateLimitMs)
                await Task.Delay(RateLimitMs - (int)elapsed);

            var info = new IpInfo { Ip = ip };

            // Reverse DNS
            try
            {
                var entry = await Dns.GetHostEntryAsync(ip);
                info.Hostname = entry.HostName;
            }
            catch
            {
                info.Hostname = "";
            }

            // Geolocation from ip-api.com
            try
            {
                var url = $"http://ip-api.com/json/{ip}?fields=status,country,countryCode,regionName,city,isp,org,as,lat,lon,timezone";
                var response = await _httpClient.GetStringAsync(url);
                _lastRequest = DateTime.UtcNow;

                var apiResult = JsonSerializer.Deserialize<IpApiResponse>(response);
                if (apiResult?.Status == "success")
                {
                    info.Country = apiResult.Country ?? "";
                    info.CountryCode = apiResult.CountryCode ?? "";
                    info.City = apiResult.City ?? "";
                    info.Region = apiResult.RegionName ?? "";
                    info.Isp = apiResult.Isp ?? "";
                    info.Org = apiResult.Org ?? "";
                    info.AsNumber = apiResult.As ?? "";
                    info.Lat = apiResult.Lat;
                    info.Lon = apiResult.Lon;
                    info.Timezone = apiResult.Timezone ?? "";
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to lookup geo info for {Ip}", ip);
            }

            _cache[ip] = info;
            return info;
        }
        finally
        {
            _rateLimiter.Release();
        }
    }

    private static bool IsPrivateOrReserved(string ip)
    {
        if (!IPAddress.TryParse(ip, out var addr)) return false;
        if (IPAddress.IsLoopback(addr)) return true;
        if (ip == "0.0.0.0" || ip == "*" || ip == "::" || ip == "::1") return true;

        var bytes = addr.GetAddressBytes();
        if (bytes.Length == 4)
        {
            // 10.x.x.x
            if (bytes[0] == 10) return true;
            // 172.16-31.x.x
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
            // 192.168.x.x
            if (bytes[0] == 192 && bytes[1] == 168) return true;
            // 169.254.x.x (link-local)
            if (bytes[0] == 169 && bytes[1] == 254) return true;
        }
        return false;
    }
}

public sealed class IpInfo
{
    [JsonPropertyName("ip")]
    public string Ip { get; set; } = "";

    [JsonPropertyName("hostname")]
    public string Hostname { get; set; } = "";

    [JsonPropertyName("country")]
    public string Country { get; set; } = "";

    [JsonPropertyName("countryCode")]
    public string CountryCode { get; set; } = "";

    [JsonPropertyName("city")]
    public string City { get; set; } = "";

    [JsonPropertyName("region")]
    public string Region { get; set; } = "";

    [JsonPropertyName("isp")]
    public string Isp { get; set; } = "";

    [JsonPropertyName("org")]
    public string Org { get; set; } = "";

    [JsonPropertyName("asNumber")]
    public string AsNumber { get; set; } = "";

    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lon")]
    public double Lon { get; set; }

    [JsonPropertyName("timezone")]
    public string Timezone { get; set; } = "";

    [JsonPropertyName("isPrivate")]
    public bool IsPrivate { get; set; }
}

internal sealed class IpApiResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("countryCode")]
    public string? CountryCode { get; set; }

    [JsonPropertyName("regionName")]
    public string? RegionName { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("isp")]
    public string? Isp { get; set; }

    [JsonPropertyName("org")]
    public string? Org { get; set; }

    [JsonPropertyName("as")]
    public string? As { get; set; }

    [JsonPropertyName("lat")]
    public double Lat { get; set; }

    [JsonPropertyName("lon")]
    public double Lon { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }
}
