using PCL.Core.App;
using PCL.Core.Minecraft.Launch.Utils;

namespace PCL;

/// <summary>
/// 旧版本 Log4j2 漏洞的检测与缓解配置注入。
/// <para>
/// 1.7.2–1.16.5 使用的 Log4j 低于 2.10，<c>-Dlog4j2.formatMsgNoLookups</c> 对这些版本无效，
/// 只能通过 <c>-Dlog4j.configurationFile</c> 指定与官方一致的修补配置来缓解 Log4Shell。
/// </para>
/// </summary>
public static class Log4jSecurity
{
    /// <summary>13w39a / 1.7.2 起改用 Log4j2；此前的版本不受 Log4Shell 影响。</summary>
    private static readonly DateTime VulnerableRangeStart = new(2013, 9, 26);

    /// <summary>1.17-pre1 起使用 Log4j 2.14，启动参数即可缓解，不再需要配置文件。</summary>
    private static readonly DateTime VulnerableRangeEnd = new(2021, 6, 8);

    /// <summary>
    /// 17w15a（2017-04-12）起控制台布局由 <c>XMLLayout</c> 改为 <c>LegacyXMLLayout</c>， 因此 1.12 与 1.7–1.11.2
    /// 必须使用不同的修补配置，否则会因找不到布局类而崩溃。
    /// </summary>
    private static readonly DateTime LegacyLayoutBoundary = new(2017, 4, 12);

    /// <summary>Log4j 2.10.0 起才支持 formatMsgNoLookups。</summary>
    private static readonly Version SafeVersion = new(2, 10);

    /// <summary>
    /// 判断实例是否处于 <c>-Dlog4j2.formatMsgNoLookups</c> 无效的版本区间。 优先使用库列表中声明的 log4j-core 版本，
    /// 未声明时退回版本发布时间判断。
    /// </summary>
    public static bool IsVulnerable(McInstance instance, out string? declaredVersion)
    {
        declaredVersion = SecurityDetection.GetLibraryVersion(instance, "org.apache.logging.log4j", "log4j-core");
        if (SecurityDetection.TryParseVersion(declaredVersion, out var version))
            return version < SafeVersion;

        return instance.releaseTime >= VulnerableRangeStart
               && instance.releaseTime < VulnerableRangeEnd;
    }

    /// <summary>
    /// 是否可以对实例注入缓解配置。用户关闭开关、启用了调试级 log4j 配置、或实例自带
    /// <c>log4j2.xml</c> 时一律不注入，以免覆盖使用者的配置。
    /// </summary>
    public static bool CanMitigate(McInstance instance)
    {
        if (!IsVulnerable(instance, out _))
            return false;
        if (Config.Launch.DisableLegacyLog4jFix)
            return false;
        if (Config.Instance.DisableLegacyLog4jFix[instance.PathInstance])
            return false;
        if (Config.Instance.UseDebugLof4j2Config[instance.PathInstance])
            return false;
        return !_HasOwnLoggingConfig(instance);
    }

    /// <summary>
    /// 释放并返回适配当前实例的修补配置路径；无法或无需缓解时返回空。
    /// </summary>
    public static string? GetMitigationConfigPath(McInstance instance)
    {
        if (!CanMitigate(instance))
            return null;

        try
        {
            return instance.releaseTime < LegacyLayoutBoundary
                ? LaunchEnvUtils.ExtractLegacyFixLog4j2Config()
                : LaunchEnvUtils.ExtractFixLog4j2Config();
        }
        catch (Exception ex)
        {
            LauncherCommon.Log(ex, "[Security] 释放 Log4j 修补配置失败", LauncherLogLevel.Debug);
            return null;
        }
    }

    /// <summary>实例目录内是否有自带（例如模组或整合包附带）的 log4j 配置。</summary>
    private static bool _HasOwnLoggingConfig(McInstance instance)
    {
        try
        {
            var path = instance.PathIndie;
            return !string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, "log4j2.xml"));
        }
        catch
        {
            return false;
        }
    }
}
