using System;
using HomeAssistantCommandPalette.Models;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace HomeAssistantCommandPalette.Pages.Domains.IconPipeline;

/// <summary>
/// The icon the user chose in the settings wins. Otherwise composes the impure asset fetcher with the pure rule layer. Asset
/// fetch wins when it returns a path (today: person avatars), then the
/// entity's own <c>mdi:</c> icon, otherwise the baked-SVG rule applies.
/// </summary>
internal sealed class CompositeIconResolver(
    IIconRules rules, IEntityAssetFetcher fetcher, Func<string, string?> chosenIcon) : IEntityIconResolver
{
    public IconInfo Resolve(HaEntity entity)
    {
        var baked = rules.Resolve(entity);
        var chosen = MdiIcons.TryGetPath(chosenIcon(entity.EntityId), entity, baked);
        if (chosen is not null) return new IconInfo(chosen);

        var fetched = fetcher.TryFetch(entity);
        if (fetched is not null) return new IconInfo(fetched);
        var mdi = MdiIcons.TryGetPath(MdiIcons.ReportedIcon(entity), entity, baked);
        return mdi is null ? baked : new IconInfo(mdi);
    }
}
