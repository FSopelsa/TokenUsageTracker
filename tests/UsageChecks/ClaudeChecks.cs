using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using TokenUsageTracker;

internal static class ClaudeChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        const string input = """
            {"session_id":"private-session","cwd":"private-workspace","context_window":{"used_percentage":99},
             "rate_limits":{"five_hour":{"used_percentage":23.5,"resets_at":1893456000},
                            "seven_day":{"used_percentage":41.2,"resets_at":1894060800}}}
            """;
        var now = DateTimeOffset.UtcNow;
        using var doc = JsonDocument.Parse(input);
        var snapshot = ClaudeUsage.Parse(doc.RootElement, now);
        check(snapshot.Primary?.Remaining == 76.5 && snapshot.Secondary?.Remaining == 58.8,
            "Claude uses reported subscription allowances rather than context-window tokens");
        check(snapshot.Primary?.ResetsAt == DateTimeOffset.FromUnixTimeSeconds(1893456000)
            && snapshot.Primary.Label == "5-hour window" && snapshot.Secondary?.Label == "Weekly window",
            "Claude reset times use Unix seconds and both subscription windows are labelled");
        using var weekly = JsonDocument.Parse("""{"rate_limits":{"seven_day":{"used_percentage":100}}}""");
        check(ClaudeUsage.Parse(weekly.RootElement, now) is { Primary: null, Secondary.Remaining: 0, Secondary.ResetsAt: null },
            "Claude weekly-only limits work without inventing a reset time");
        foreach (string used in new[] { "-1", "101", "\"40\"", "null", "true", "1e400" })
        {
            using var invalid = JsonDocument.Parse("{\"rate_limits\":{\"five_hour\":{\"used_percentage\":" + used + "}}}");
            check(ClaudeUsage.Parse(invalid.RootElement, now).Primary is null, "Claude rejects invalid usage percentage " + used);
        }
        string root = Path.Combine(Path.GetTempPath(), "ClaudeUsageChecks-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try
        {
            string raceFolder = Path.Combine(root, "race");
            Directory.CreateDirectory(raceFolder);
            string raceSettings = Path.Combine(raceFolder, "settings.json");
            File.WriteAllText(raceSettings, JsonSerializer.Serialize(new { padding = new string('x', 30_000_000), value = "old" }));
            using var watcher = new FileSystemWatcher(raceFolder, "settings.json.*.tmp");
            using var changed = new ManualResetEventSlim();
            watcher.Created += (_, _) => { File.WriteAllText(raceSettings, "{\"value\":\"new\"}"); changed.Set(); };
            watcher.EnableRaisingEvents = true;
            try { ClaudeUsage.ConfigureStatusLine(raceFolder, Environment.ProcessPath!); } catch (IOException) { }
            check(changed.Wait(TimeSpan.FromSeconds(10)) && JsonNode.Parse(File.ReadAllText(raceSettings))?["value"]?.GetValue<string>() == "new",
                "Claude setup preserves settings updated after validation");
            check(ClaudeUsage.Read(root) is { Snapshot: null, Error: not null }, "Missing Claude setup gives an actionable empty state");
            ClaudeUsage.Capture(input, root, now);
            check(ClaudeUsage.Read(root).Snapshot?.Primary?.Remaining == 76.5, "Claude status-line updates reach the cached usage reader");
            string cache = Path.Combine(root, "usage-widget", "usage.json");
            string contents = File.ReadAllText(cache);
            check(!contents.Contains("private-session") && !contents.Contains("private-workspace") && !contents.Contains("context_window"),
                "Claude bridge saves no session, workspace, transcript or context metadata");
            ClaudeUsage.Capture("""{"rate_limits":{"five_hour":{"used_percentage":90}}}""", root, now.AddMinutes(-1));
            check(ClaudeUsage.Read(root).Snapshot?.Primary?.Remaining == 76.5, "An older status-line reading cannot replace a newer saved one");
            string before = File.ReadAllText(cache);
            ClaudeUsage.Capture("{}", root, now.AddMinutes(1));
            check(File.ReadAllText(cache) == before && ClaudeUsage.Read(root).Snapshot?.Primary?.Remaining == 76.5,
                "A status line without rate limits, such as before the first reply, leaves the saved reading unchanged");
            ClaudeUsage.Capture("{\"rate_limits\":{\"five_hour\":{\"used_percentage\":\"x\"}}}", root, now.AddMinutes(2));
            check(File.ReadAllText(cache) == before, "An invalid windowless update keeps the last good reading");
            ClaudeUsage.Capture("{}", root, now.AddMinutes(1));
            check(ClaudeUsage.Read(root).Snapshot is { Primary.Remaining: 76.5 } kept && kept.Timestamp == now,
                "A new Claude session without reported limits keeps the last allowance and its reading time");
            ClaudeUsage.Capture(input.Replace("23.5", "10"), root, now.AddMinutes(2));
            check(ClaudeUsage.Read(root).Snapshot is { Primary.Remaining: 76.5 } higher && higher.Timestamp == now,
                "An idle session's lower usage for the same window cannot replace a newer reading or refresh its age");
            ClaudeUsage.Capture(input.Replace("23.5", "30"), root, now.AddMinutes(3));
            check(ClaudeUsage.Read(root).Snapshot is { Primary.Remaining: 70 } rose && rose.Timestamp == now.AddMinutes(3),
                "Higher usage for the same window updates the reading and its age");
            ClaudeUsage.Capture(input.Replace("23.5", "5").Replace("1893456000", "1893474000"), root, now.AddMinutes(4));
            check(ClaudeUsage.Read(root).Snapshot?.Primary is { Remaining: 95 } next && next.ResetsAt == DateTimeOffset.FromUnixTimeSeconds(1893474000),
                "A new window replaces the stored window even with lower usage");
            var expired = new UsageWindow(50, 300, now.AddMinutes(-1));
            check(ClaudeUsage.Merge(null, expired, now) is null, "An absent window does not keep a window whose reset has passed");

            using (var cached = JsonDocument.Parse("""{"prompt_cache":{"expires_at":1893456000,"recache_tokens_if_cold":183402,"misses":3}}"""))
                check(ClaudeUsage.Parse(cached.RootElement, now).Cache is { RecacheTokens: 183402 } c && c.ExpiresAt == DateTimeOffset.FromUnixTimeSeconds(1893456000),
                    "Claude prompt-cache expiry and re-cache size are read from the status line");
            foreach (string bad in new[] { """{"expires_at":-5}""", """{"expires_at":"soon"}""", """{"recache_tokens_if_cold":-1}""", """{"expires_at":null,"recache_tokens_if_cold":1.5}""", "[]" })
            {
                using var invalid = JsonDocument.Parse("{\"prompt_cache\":" + bad + "}");
                check(ClaudeUsage.Parse(invalid.RootElement, now).Cache is null, "Invalid prompt-cache data is not displayed: " + bad);
            }
            var cacheNow = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
            check(new PromptCache(cacheNow.AddSeconds(170), 183402).Describe(cacheNow) == "Cache cold in 3m · re-cache ~183k tokens"
                && new PromptCache(cacheNow.AddSeconds(5), null).Describe(cacheNow) == "Cache cold in 1m"
                && new PromptCache(cacheNow.AddSeconds(-5), 950).Describe(cacheNow) == "Cache cold · next prompt re-caches ~950 tokens"
                && new PromptCache(null, 183402).Describe(cacheNow) == "Cache cold · next prompt re-caches ~183k tokens",
                "Prompt-cache text counts down while warm and states the re-cache cost once cold");
            ClaudeUsage.Capture("""{"prompt_cache":{"expires_at":1893456000,"recache_tokens_if_cold":183402}}""", root, now.AddMinutes(5));
            ClaudeUsage.Capture("{}", root, now.AddMinutes(6));
            check(ClaudeUsage.Read(root).Snapshot is { Cache.RecacheTokens: 183402, Primary.Remaining: 95 },
                "Prompt-cache data and allowances survive a session start that reports neither");

            ClaudeUsage.Capture("""{"rate_limits":{"seven_day":{"used_percentage":41.2,"resets_at":1894060800}}}""", root, now.AddMinutes(5));
            check(ClaudeUsage.Read(root).Snapshot is { Primary: null, Secondary.Remaining: 58.8 },
                "A fresh update without a five-hour window does not revive the older five-hour allowance");
            ClaudeUsage.Capture("""{"rate_limits_available":false,"prompt_cache":{"recache_tokens_if_cold":1}}""", root, now.AddMinutes(5));
            check(ClaudeUsage.Read(root).Snapshot is null, "Unavailable subscription limits clear a cached reading even with prompt-cache data");
            check(!Directory.EnumerateFiles(Path.Combine(root, "usage-widget"), "*.tmp").Any(), "Snapshot writes leave no temporary files behind");
            File.Delete(cache);
            ClaudeUsage.Capture(input, root, now);
            try { ClaudeUsage.Capture("{", root, now); } catch (JsonException) { }
            check(ClaudeUsage.Read(root).Snapshot?.Primary?.Remaining == 76.5, "Malformed status-line input cannot corrupt a complete cached reading");
            ClaudeUsage.Capture(input, root, now.AddDays(1));
            check(ClaudeUsage.Read(root).Snapshot is null, "Claude snapshots with future timestamps are not displayed as real usage");
            File.WriteAllText(cache, "[]");
            check(ClaudeUsage.Read(root).Snapshot is null, "Corrupt Claude cache files produce an empty state without crashing");

            string config = Path.Combine(root, "settings.json");
            const string original = "{\"permissions\":{\"allow\":[\"Read\"]},\"theme\":\"dark\"}";
            File.WriteAllText(config, original);
            string executable = Environment.ProcessPath!;
            check(ClaudeUsage.ConfigureStatusLine(root, executable), "Claude setup can connect a new status line");
            using (var settings = JsonDocument.Parse(File.ReadAllText(config)))
            {
                check(settings.RootElement.GetProperty("theme").GetString() == "dark"
                    && settings.RootElement.GetProperty("permissions").GetProperty("allow")[0].GetString() == "Read",
                    "Claude setup preserves unrelated settings and permissions");
            }
            check(File.ReadAllText(config + ".usage-widget.bak") == original, "Claude setup preserves an exact backup of existing settings");
            string configured = File.ReadAllText(config);
            check(ClaudeUsage.ConfigureStatusLine(root, executable) && File.ReadAllText(config) == configured, "Repeating Claude setup is idempotent");
            check(JsonNode.Parse(configured)?["statusLine"]?["refreshInterval"]?.GetValue<int>() == 60,
                "Claude setup adds a refresh interval so the snapshot updates while a session waits on subagents");
            File.WriteAllText(config, configured.Replace("\"refreshInterval\": 60", "\"refreshInterval\": 5"));
            check(ClaudeUsage.ConfigureStatusLine(root, executable) && JsonNode.Parse(File.ReadAllText(config))?["statusLine"]?["refreshInterval"]?.GetValue<int>() == 5,
                "Claude setup keeps a user-chosen refresh interval");
            var older = JsonNode.Parse(configured)!.AsObject();
            older["statusLine"]!.AsObject().Remove("refreshInterval");
            File.WriteAllText(config, older.ToJsonString());
            check(ClaudeUsage.ConfigureStatusLine(root, executable) && JsonNode.Parse(File.ReadAllText(config))?["statusLine"]?["refreshInterval"]?.GetValue<int>() == 60,
                "Rerunning setup adds the refresh interval to an existing widget status line");
            check(ClaudeUsage.ConfigureStatusLine(root, executable + ".moved"), "Claude setup can reconnect a relocated widget-owned status line");
            check(ClaudeUsage.GetStatusLineState(root, executable + ".moved") == ClaudeUsage.StatusLineState.Connected
                && ClaudeUsage.GetStatusLineState(root, executable) == ClaudeUsage.StatusLineState.OtherWidgetPath,
                "A moved widget reports the older status-line location instead of silently keeping it");
            const string custom = "{\"statusLine\":{\"type\":\"command\",\"command\":\"my-custom-script\",\"padding\":2}}";
            File.WriteAllText(config, custom);
            check(!ClaudeUsage.ConfigureStatusLine(root, executable) && File.ReadAllText(config) == custom,
                "Claude setup never overwrites a custom status line");
            check(ClaudeUsage.GetStatusLineState(root, executable) == ClaudeUsage.StatusLineState.Custom,
                "A custom status line is reported as custom, not as a widget path");
            File.WriteAllText(config, "{");
            try { ClaudeUsage.ConfigureStatusLine(root, executable); } catch (JsonException) { }
            check(File.ReadAllText(config) == "{", "Claude setup never overwrites malformed settings");
            check(new WidgetSettings().Provider == "Codex", "Existing widget settings continue to select Codex by default");

            string localData = Path.Combine(root, "local-app-data");
            string legacyDir = Path.Combine(localData, AppData.LegacyFolderName);
            Directory.CreateDirectory(legacyDir);
            File.WriteAllText(Path.Combine(legacyDir, "settings.json"), "{\"CompactMode\":true}");
            check(AppData.MigrateLegacyFolder(localData)
                && File.ReadAllText(Path.Combine(AppData.Folder(localData), "settings.json")) == "{\"CompactMode\":true}"
                && !Directory.Exists(legacyDir), "The pre-rename settings folder moves to the new name on first launch");
            check(!AppData.MigrateLegacyFolder(localData), "Migration does nothing once the new folder exists");
            Directory.CreateDirectory(legacyDir);
            File.WriteAllText(Path.Combine(legacyDir, "settings.json"), "{\"CompactMode\":false}");
            check(!AppData.MigrateLegacyFolder(localData)
                && File.ReadAllText(Path.Combine(AppData.Folder(localData), "settings.json")) == "{\"CompactMode\":true}"
                && File.Exists(Path.Combine(legacyDir, "settings.json")), "An existing new folder wins and the old one is left untouched");

            if (OperatingSystem.IsWindows())
            {
                var start = new ProcessStartInfo("powershell.exe")
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
                };
                start.ArgumentList.Add("-NoProfile"); start.ArgumentList.Add("-NonInteractive");
                start.ArgumentList.Add("-Command"); start.ArgumentList.Add(ClaudeUsage.BridgeCommand(executable));
                start.Environment["CLAUDE_CONFIG_DIR"] = root;
                using var process = Process.Start(start)!;
                await process.StandardInput.WriteAsync(input); process.StandardInput.Close();
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                try { await process.WaitForExitAsync(timeout.Token); }
                catch (OperationCanceledException) { process.Kill(entireProcessTree: true); throw; }
                string output = await stdout, errors = await stderr;
                if (process.ExitCode != 0 || errors.Length != 0 || !output.Contains("76.5%"))
                    Console.Error.WriteLine($"Bridge diagnostic: exit={process.ExitCode}, stdout={output}, stderr={errors}");
                check(process.ExitCode == 0 && errors.Length == 0 && output.Contains("76.5%")
                    && ClaudeUsage.Read(root).Snapshot?.Secondary?.Remaining == 58.8,
                    "Generated Windows status-line command passes stdin to the bridge and returns usable terminal output");
            }
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
