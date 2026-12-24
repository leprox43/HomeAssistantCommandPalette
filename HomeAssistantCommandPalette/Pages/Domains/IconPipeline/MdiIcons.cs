using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using HomeAssistantCommandPalette.Models;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HomeAssistantCommandPalette.Pages.Domains.IconPipeline;

/// <summary>
/// Resolves the <c>mdi:*</c> icon Home Assistant reports for an entity.
/// The whole Material Design Icons set ships as one compressed resource;
/// CmdPal loads icons by path and can't tint them, so each icon + color
/// pair is written to a temp file the first time it is needed.
/// </summary>
internal static class MdiIcons
{
    private const string Prefix = "mdi:";
    private const string ResourceName = "mdi.tsv.gz";

    // Same palette as the baked SVGs under Assets/Icons.
    private const string Blue = "178CFB";
    private const string Yellow = "FECF02";
    private const string Grey = "888888";
    private const string Red = "FF4D4F";

    private static readonly Lazy<Dictionary<string, string>> Paths = new(Load);

    /// <summary>The icon Home Assistant reports for the entity, if any.</summary>
    public static string? ReportedIcon(HaEntity entity)
        => entity.Attributes.TryGetValue("icon", out var raw) ? raw as string : null;

    /// <summary>
    /// Path of <paramref name="icon"/>, tinted like <paramref name="baked"/>
    /// so on / off / unavailable stay recognizable. <c>null</c> when it
    /// isn't a known <c>mdi:</c> icon or the file can't be written.
    /// </summary>
    public static string? TryGetPath(string? icon, HaEntity entity, IconInfo baked)
    {
        if (icon is null || !icon.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var name = icon[Prefix.Length..].Trim().ToLowerInvariant();
        // Only names from the bundled set reach the file system.
        if (!Paths.Value.TryGetValue(name, out var data))
        {
            return null;
        }

        var color = string.Equals(entity.State, "unavailable", StringComparison.OrdinalIgnoreCase)
            ? Grey
            : ColorOf(baked.Light?.Icon);
        return WriteSvg(name, color, data);
    }

    internal static string ColorOf(string? bakedPath)
    {
        // Baked variants carry their tint in the file name suffix.
        var stem = Path.GetFileNameWithoutExtension(bakedPath ?? string.Empty);
        if (stem.EndsWith("-on", StringComparison.Ordinal)) return Yellow;
        if (stem.EndsWith("-low", StringComparison.Ordinal)) return Red;
        if (stem.EndsWith("-unavailable", StringComparison.Ordinal)) return Grey;
        return Blue;
    }

    private static string? WriteSvg(string name, string color, string data)
    {
        try
        {
            var dir = Path.Combine(Path.GetTempPath(), "HomeAssistantCommandPalette", "mdi");
            var path = Path.Combine(dir, $"{name}-{color}.svg");
            // Checked every time: temp cleaners may remove it mid-session.
            if (File.Exists(path)) return path;

            Directory.CreateDirectory(dir);
            var partial = Path.Combine(dir, Path.GetRandomFileName());
            File.WriteAllText(partial,
                "<svg width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" xmlns=\"http://www.w3.org/2000/svg\">"
                + $"<path fill=\"#{color}\" d=\"{data}\"/></svg>");
            File.Move(partial, path, overwrite: true);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Dictionary<string, string> Load()
    {
        var icons = new Dictionary<string, string>(8000, StringComparer.Ordinal);
        using var resource = typeof(MdiIcons).Assembly.GetManifestResourceStream(ResourceName);
        if (resource is null) return icons;

        using var reader = new StreamReader(new GZipStream(resource, CompressionMode.Decompress));
        while (reader.ReadLine() is { } line)
        {
            var tab = line.IndexOf('\t');
            if (tab > 0) icons[line[..tab]] = line[(tab + 1)..];
        }
        return icons;
    }
}
