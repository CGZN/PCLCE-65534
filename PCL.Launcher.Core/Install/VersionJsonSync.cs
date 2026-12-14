using System.Text;
using System.Text.Json.Nodes;
using PCL.Core.App.Localization;
using PCL.Core.IO;
using PCL.Network;

namespace PCL;

/// <summary>版本文件与原版清单对比的结果。</summary>
public enum VersionJsonSyncState
{
    /// <summary>本地内容已与官方一致。</summary>
    UpToDate,

    /// <summary>存在可同步的差异。</summary>
    HasChanges,

    /// <summary>无法定位原版版本或官方文件，只能重装。</summary>
    Unavailable
}

/// <summary>版本文件同步的检查结果。</summary>
public sealed class VersionJsonSyncResult
{
    public required VersionJsonSyncState State { get; init; }

    /// <summary>该实例最终继承的原版版本名。</summary>
    public string VanillaName { get; init; } = "";

    /// <summary>差异条目，形如 <c>libraries  org.lwjgl:lwjgl-freetype  3.3.3 → 3.4.3</c>。</summary>
    public IReadOnlyList<string> Changes { get; init; } = [];

    /// <summary>写入用的完整 JSON；只有 <see cref="VersionJsonSyncState.HasChanges" /> 时非空。</summary>
    public JsonObject? UpdatedJson { get; init; }

    /// <summary>原版版本文件在磁盘上的路径。</summary>
    public string? LocalPath { get; init; }

    /// <summary>不可用时的原因描述。</summary>
    public string? Reason { get; init; }
}

/// <summary>
/// 原版版本文件的校验与更新。
/// <para>
/// 版本文件是安装时落盘的副本，启动器不会在启动时重新拉取，因此 Mojang 事后修补的库版本
/// （例如 Minecraft2Shell 修复后的 lwjgl-freetype）不会自动生效。这里提供一次用户主动触发的对比，
/// 只同步 <c>libraries</c>、<c>assetIndex</c>、<c>downloads</c>、<c>logging</c> 四个字段，
/// 保留加载器、<c>inheritsFrom</c> 与其余个人改动。
/// </para>
/// </summary>
public static class VersionJsonSync
{
    private const string ManifestUrl = "https://launchermeta.mojang.com/mc/game/version_manifest.json";

    /// <summary>只同步这些字段，其余内容原样保留。</summary>
    private static readonly string[] SyncFields = ["libraries", "assetIndex", "downloads", "logging"];

    /// <summary>1.20.5（24w03a）起才使用 FreeType 渲染资源包字体。</summary>
    private static readonly DateTime FreeTypeRangeStart = new(2024, 4, 23);

    /// <summary>3.4.x 起包含 Minecraft2Shell 使用的 FreeType 修复。</summary>
    private static readonly Version FreeTypeSafeVersion = new(3, 4);

    /// <summary>差异条目的展示上限，超出部分只给数量。</summary>
    private const int MaxChangeLines = 12;

    /// <summary>对比本地版本文件与官方清单。会联网，需在工作线程调用。</summary>
    public static VersionJsonSyncResult Check(McInstance instance)
    {
        try
        {
            return _CheckCore(instance);
        }
        catch (Exception ex)
        {
            LauncherCommon.Log(ex, "版本文件同步：对比失败");
            return new VersionJsonSyncResult
            {
                State = VersionJsonSyncState.Unavailable,
                Reason = ex.Message
            };
        }
    }

    private static VersionJsonSyncResult _CheckCore(McInstance instance)
    {
        var vanillaName = _GetVanillaName(instance);
        if (string.IsNullOrWhiteSpace(vanillaName))
            return new VersionJsonSyncResult
            {
                State = VersionJsonSyncState.Unavailable,
                Reason = Lang.Text("Instance.Overall.SyncVersionJson.Reason.NoVanilla")
            };

        var localPath = _GetLocalPath(vanillaName);
        if (localPath is null || !File.Exists(localPath))
            return new VersionJsonSyncResult
            {
                State = VersionJsonSyncState.Unavailable,
                VanillaName = vanillaName,
                Reason = Lang.Text("Instance.Overall.SyncVersionJson.Reason.NoLocalJson", vanillaName)
            };

        var localJson = (JsonObject)LauncherCommon.GetJson(Files.ReadAllTextOrEmpty(localPath));
        var versionUrl = _FindVersionUrl(vanillaName);
        if (versionUrl is null)
            return new VersionJsonSyncResult
            {
                State = VersionJsonSyncState.Unavailable,
                VanillaName = vanillaName,
                LocalPath = localPath,
                Reason = Lang.Text("Instance.Overall.SyncVersionJson.Reason.NotFoundInManifest", vanillaName)
            };

        var officialJson = _FetchJson(versionUrl);
        var changes = _Diff(localJson, officialJson);
        LauncherCommon.Log(
            $"[Version] {vanillaName} 版本文件对比完成，差异 {changes.Count} 项",
            LauncherLogLevel.Developer);
        if (changes.Count == 0)
            return new VersionJsonSyncResult
            {
                State = VersionJsonSyncState.UpToDate,
                VanillaName = vanillaName,
                LocalPath = localPath
            };

        if (changes.Count > MaxChangeLines)
        {
            var extra = changes.Count - MaxChangeLines;
            changes = changes.Take(MaxChangeLines).ToList();
            changes.Add($"… (+{extra})");
        }

        return new VersionJsonSyncResult
        {
            State = VersionJsonSyncState.HasChanges,
            VanillaName = vanillaName,
            Changes = changes,
            UpdatedJson = _BuildUpdated(localJson, officialJson),
            LocalPath = localPath
        };
    }

    /// <summary>
    /// 写入更新后的版本文件，写入前在同目录保留一份 <c>.pclbak</c> 备份。
    /// 成功返回 <c>null</c>，失败返回错误描述。
    /// </summary>
    public static string? Apply(VersionJsonSyncResult result)
    {
        if (result.UpdatedJson is null || string.IsNullOrWhiteSpace(result.LocalPath))
            return Lang.Text("Instance.Overall.SyncVersionJson.Reason.NothingToApply");

        try
        {
            var backupPath = result.LocalPath + ".pclbak";
            if (File.Exists(result.LocalPath))
                File.Copy(result.LocalPath, backupPath, true);

            // 与原版写入惯例一致：无 BOM 的 UTF-8
            Files.WriteAllText(result.LocalPath, result.UpdatedJson.ToString(), new UTF8Encoding(false));
            LauncherCommon.Log($"[Version] 已更新版本文件：{result.LocalPath}（备份：{backupPath}）");
            return null;
        }
        catch (Exception ex)
        {
            LauncherCommon.Log(ex, "更新版本文件失败：" + result.LocalPath);
            return ex.Message;
        }
    }

    /// <summary>
    /// 安装完成后检查 <c>lwjgl-freetype</c> 是否仍是受影响版本。
    /// 正常情况下新装实例会拿到官方最新的版本文件，这里只用于发现镜像或缓存返回了过期内容的情况。
    /// </summary>
    public static void WarnIfFreeTypeOutdated(McInstance instance)
    {
        try
        {
            if (!instance.IsLoaded)
                instance.Load();
            if (instance.releaseTime < FreeTypeRangeStart)
                return;

            var declaredVersion = SecurityDetection.GetLibraryVersion(instance, "org.lwjgl", "lwjgl-freetype");
            if (!SecurityDetection.TryParseVersion(declaredVersion, out var version) || version >= FreeTypeSafeVersion)
                return;

            LauncherCommon.Log(
                $"警告：[Security] {instance.Name} 的版本文件中 lwjgl-freetype 仍为 {declaredVersion}，" +
                "该版本受 Minecraft2Shell 影响，建议重装该版本或在实例页更新版本文件");
        }
        catch (Exception ex)
        {
            LauncherCommon.Log(ex, "安装后检查 lwjgl-freetype 版本失败", LauncherLogLevel.Debug);
        }
    }

    /// <summary>沿继承链找到最底层的原版版本名。</summary>
    private static string? _GetVanillaName(McInstance instance)
    {
        try
        {
            var current = instance;
            for (var depth = 0; depth < 16; depth++)
            {
                var parent = current.InheritInstanceName;
                if (string.IsNullOrWhiteSpace(parent) || parent == current.Name)
                    return current.Name;
                current = new McInstance(parent);
            }

            return current.Name;
        }
        catch (Exception ex)
        {
            LauncherCommon.Log(ex, "版本文件同步：解析原版版本名失败", LauncherLogLevel.Debug);
            return null;
        }
    }

    private static string? _GetLocalPath(string vanillaName)
    {
        var folder = LauncherPaths.MinecraftFolder;
        return string.IsNullOrWhiteSpace(folder)
            ? null
            : Path.Combine(folder, "versions", vanillaName, vanillaName + ".json");
    }

    private static string? _FindVersionUrl(string versionId)
    {
        var manifest = _FetchJson(ManifestUrl);
        foreach (var node in manifest["versions"]?.AsArray() ?? [])
        {
            if (node?["id"]?.ToString() != versionId)
                continue;
            var url = node["url"]?.ToString();
            if (!string.IsNullOrWhiteSpace(url))
                return url;
        }

        return null;
    }

    private static JsonObject _FetchJson(string url)
    {
        var sources = GameDownload.DlSourceLauncherOrMetaGet(url).ToList();
        if (sources.Count == 0)
            throw new Exception(Lang.Text("Minecraft.Download.Error.NoJsonDownloadAddress"));

        return (JsonObject)Requester.FetchJson(
            sources[0],
            new RequestParam
            {
                FallbackUrl = sources.Count > 1 ? sources[1] : null,
                Timeout = 30000,
                Retries = 2
            });
    }

    /// <summary>对比四个同步字段，产出可直接展示的差异条目。</summary>
    private static List<string> _Diff(JsonObject local, JsonObject official)
    {
        var changes = new List<string>();
        _DiffLibraries(local, official, changes);

        var localAssetIndex = local["assetIndex"]?["id"]?.ToString();
        var officialAssetIndex = official["assetIndex"]?["id"]?.ToString();
        if (!string.Equals(localAssetIndex, officialAssetIndex, StringComparison.Ordinal))
            changes.Add($"assetIndex  {localAssetIndex ?? "-"} → {officialAssetIndex ?? "-"}");

        var localClient = local["downloads"]?["client"]?["sha1"]?.ToString();
        var officialClient = official["downloads"]?["client"]?["sha1"]?.ToString();
        if (!string.Equals(localClient, officialClient, StringComparison.Ordinal))
            changes.Add(
                $"downloads.client  {_ShortHash(localClient)} → {_ShortHash(officialClient)}");

        var localLogging = local["logging"]?["client"]?["file"]?["id"]?.ToString();
        var officialLogging = official["logging"]?["client"]?["file"]?["id"]?.ToString();
        if (!string.Equals(localLogging, officialLogging, StringComparison.Ordinal))
            changes.Add($"logging  {localLogging ?? "-"} → {officialLogging ?? "-"}");

        return changes;
    }

    /// <summary>
    /// 按 <c>group:artifact</c> 对比库版本。版本号写在 <c>name</c> 里，所以升版表现为同名条目的版本段变化。
    /// </summary>
    private static void _DiffLibraries(JsonObject local, JsonObject official, List<string> changes)
    {
        var localMap = _ToLibraryMap(local);
        var officialMap = _ToLibraryMap(official);

        foreach (var (key, entry) in officialMap)
        {
            if (!localMap.TryGetValue(key, out var current))
            {
                changes.Add($"libraries  + {entry.Name}");
                continue;
            }

            if (!string.Equals(current.Version, entry.Version, StringComparison.Ordinal))
                changes.Add($"libraries  {key}  {current.Version} → {entry.Version}");
        }

        foreach (var (key, entry) in localMap)
            if (!officialMap.ContainsKey(key))
                changes.Add($"libraries  - {entry.Name}");
    }

    private static Dictionary<string, (string Name, string Version)> _ToLibraryMap(JsonObject json)
    {
        var map = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        if (json["libraries"] is not JsonArray libraries)
            return map;

        foreach (var node in libraries)
        {
            var name = node?["name"]?.ToString();
            if (string.IsNullOrWhiteSpace(name))
                continue;
            var parts = name.Split(':');
            if (parts.Length < 3)
                continue;
            map[$"{parts[0]}:{parts[1]}"] = (name, parts[2]);
        }

        return map;
    }

    /// <summary>以本地 JSON 为基底，只替换同步字段，其余内容（加载器、inheritsFrom、个人改动）保持原样。</summary>
    private static JsonObject _BuildUpdated(JsonObject local, JsonObject official)
    {
        var updated = (JsonObject)local.DeepClone();
        foreach (var key in SyncFields)
        {
            if (official[key] is { } node)
                updated[key] = node.DeepClone();
            else
                updated.Remove(key);
        }

        return updated;
    }

    private static string _ShortHash(string? hash) =>
        string.IsNullOrEmpty(hash) ? "-" : hash[..Math.Min(8, hash.Length)];
}
