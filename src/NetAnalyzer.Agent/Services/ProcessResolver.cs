using System.Collections.Concurrent;
using System.Diagnostics;

namespace NetAnalyzer.Agent.Services;

public sealed class ProcessResolver
{
    private readonly ConcurrentDictionary<uint, (string Name, string Path, DateTime CachedAt)> _cache = new();
    private static readonly TimeSpan CacheExpiry = TimeSpan.FromSeconds(10);

    public (string Name, string Path) Resolve(uint pid)
    {
        if (pid == 0) return ("System Idle Process", "");
        if (pid == 4) return ("System", "");

        if (_cache.TryGetValue(pid, out var cached) && 
            DateTime.UtcNow - cached.CachedAt < CacheExpiry)
        {
            return (cached.Name, cached.Path);
        }

        try
        {
            using var process = Process.GetProcessById((int)pid);
            var name = process.ProcessName;
            var path = "";
            try { path = process.MainModule?.FileName ?? ""; } catch { }
            
            _cache[pid] = (name, path, DateTime.UtcNow);
            return (name, path);
        }
        catch
        {
            _cache[pid] = ("<exited>", "", DateTime.UtcNow);
            return ("<exited>", "");
        }
    }

    public void PurgeStale()
    {
        var cutoff = DateTime.UtcNow - CacheExpiry * 3;
        foreach (var kvp in _cache)
        {
            if (kvp.Value.CachedAt < cutoff)
                _cache.TryRemove(kvp.Key, out _);
        }
    }
}
