using PCL.Core.App;
using PCL.Core.App.Localization;

namespace PCL;

/// <summary>
/// 启动前的客户端安全检查（P0 阶段）。
/// 仅做检测与提示，任何情况下都不会中断启动流程。
/// <para>覆盖两类问题：Log4j2 远程代码执行（Log4Shell）与 Minecraft2Shell（lwjgl-freetype 字体越界写）。</para>
/// </summary>
public static class ClientSecurityCheck
{
    /// <summary>13w39a / 1.7.2 起改用 Log4j2；此前的版本不受 Log4Shell 影响。</summary>
    private static readonly DateTime Log4JRangeStart = new(2013, 9, 26);

    /// <summary>1.17-pre1 起使用 Log4j 2.14，启动器注入的参数即可缓解，故此后的版本不再提示。</summary>
    private static readonly DateTime Log4JRangeEnd = new(2021, 6, 8);

    /// <summary>1.20.5（24w03a）起改用 FreeType 渲染资源包字体；此前使用 stb_truetype，不受影响。</summary>
    private static readonly DateTime FreeTypeRangeStart = new(2024, 4, 23);

    /// <summary>判定为存在风险的边界版本：Log4j 2.10.0 起才支持 formatMsgNoLookups。</summary>
    private static readonly Version Log4JSafeVersion = new(2, 10);

    /// <summary>3.4.x（mojang 分支）起包含 FreeType 修复。</summary>
    private static readonly Version FreeTypeSafeVersion = new(3, 4);

    /// <summary>
    /// 执行安全检查。调用方应保证实例已通过基础校验并完成加载。
    /// </summary>
    public static void Run(McInstance instance)
    {
        try
        {
            _CheckLog4J(instance);
            _CheckFreeType(instance);
        }
        catch (Exception ex)
        {
            // 安全检查本身不应影响启动，出现任何异常都只记录日志
            LauncherCommon.Log(ex, "[Security] 客户端安全检查执行失败，已跳过", LauncherLogLevel.Debug);
        }
    }

    private static void _CheckLog4J(McInstance instance)
    {
        var declaredVersion = _GetLibraryVersion(instance, "org.apache.logging.log4j", "log4j-core");
        bool vulnerable;
        if (_TryParseVersion(declaredVersion, out var version))
            vulnerable = version < Log4JSafeVersion;
        else
            vulnerable = instance.releaseTime >= Log4JRangeStart
                         && instance.releaseTime < Log4JRangeEnd;

        GameLaunch.McLaunchLog(
            $"[Security] Log4j2 版本：{declaredVersion ?? "未在库列表中声明"}，判定为{(vulnerable ? "存在风险" : "安全")}");
        if (!vulnerable || States.Hint.LaunchLog4J)
            return;

        var choice = LaunchUi.ShowMessageBox(
            Lang.Text("Minecraft.Launch.Precheck.Log4J.Message", instance.Name),
            Lang.Text("Minecraft.Launch.Precheck.Log4J.Title"),
            Lang.Text("Common.Action.Confirm"),
            Lang.Text("Common.Hint.DoNotShowAgain"),
            isWarn: true);
        if (choice == 2)
            States.Hint.LaunchLog4J = true;
    }

    private static void _CheckFreeType(McInstance instance)
    {
        var declaredVersion = _GetLibraryVersion(instance, "org.lwjgl", "lwjgl-freetype");
        if (declaredVersion is null)
        {
            // 1.20.4 及更早不依赖 FreeType，无需提示
            if (instance.releaseTime >= FreeTypeRangeStart)
                GameLaunch.McLaunchLog("[Security] 未在库列表中找到 lwjgl-freetype");
            return;
        }

        if (!_TryParseVersion(declaredVersion, out var version))
        {
            GameLaunch.McLaunchLog($"[Security] 无法解析 lwjgl-freetype 版本：{declaredVersion}");
            return;
        }

        var vulnerable = version < FreeTypeSafeVersion;
        GameLaunch.McLaunchLog(
            $"[Security] lwjgl-freetype 版本：{declaredVersion}，判定为{(vulnerable ? "存在风险" : "安全")}");
        if (!vulnerable || States.Hint.LaunchFreeType)
            return;

        var choice = LaunchUi.ShowMessageBox(
            Lang.Text("Minecraft.Launch.Precheck.FreeType.Message", instance.Name, declaredVersion),
            Lang.Text("Minecraft.Launch.Precheck.FreeType.Title"),
            Lang.Text("Common.Action.Confirm"),
            Lang.Text("Common.Hint.DoNotShowAgain"),
            isWarn: true);
        if (choice == 2)
            States.Hint.LaunchFreeType = true;
    }

    /// <summary>从实例的库列表中取值，返回原始版本号字符串；未声明则返回空。</summary>
    private static string? _GetLibraryVersion(McInstance instance, string group, string artifact)
    {
        foreach (var library in Libraries.McLibListGet(instance, false))
        {
            if (string.IsNullOrWhiteSpace(library.OriginalName))
                continue;
            var parts = library.OriginalName.Split(':');
            if (parts.Length < 3)
                continue;
            if (!parts[0].Equals(group, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!parts[1].Equals(artifact, StringComparison.OrdinalIgnoreCase))
                continue;
            return parts[2];
        }

        return null;
    }

    /// <summary>
    /// 解析形如 <c>3.4.3-mojang-2.15.0</c>、<c>2.8.1</c> 的版本号，忽略后缀。
    /// </summary>
    private static bool _TryParseVersion(string? raw, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var head = raw.Split('-')[0];
        var numbers = new List<int>();
        foreach (var part in head.Split('.'))
        {
            if (!int.TryParse(part, out var value))
                break;
            numbers.Add(value);
        }

        if (numbers.Count == 0)
            return false;
        while (numbers.Count < 3)
            numbers.Add(0);

        version = new Version(numbers[0], numbers[1], numbers[2]);
        return true;
    }
}
