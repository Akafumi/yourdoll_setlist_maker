using System.Text.RegularExpressions;
using SetlistMaker.Api.Dtos;
using SetlistMaker.Api.Models;

namespace SetlistMaker.Api.Services;

/// <summary>
/// セットリストおよび楽曲データのドメイン正規化ヘルパ．
/// </summary>
public static partial class SetlistDomainHelper
{
    [GeneratedRegex(@"^(\d{1,3}):([0-5]\d)$")]
    private static partial Regex TimeFormatRegex();

    /// <summary>
    /// TIME文字列を検証し，mm:ss 形式 (2桁以上ゼロ埋め) に正規化します．
    /// </summary>
    public static bool TryNormalizeTimeText(string? input, out string normalized, out string errorMessage)
    {
        var trimmed = (input ?? string.Empty).Trim();
        var match = TimeFormatRegex().Match(trimmed);
        if (!match.Success)
        {
            normalized = string.Empty;
            errorMessage = "TIMEは mm:ss 形式 (例: 04:06) で入力してください．";
            return false;
        }

        var minutes = int.Parse(match.Groups[1].Value);
        var seconds = int.Parse(match.Groups[2].Value);
        normalized = $"{minutes:D2}:{seconds:D2}";
        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// 明細リクエスト一覧から自動採番 (#) とキッカケ既定値を適用した SetlistItem 群を構築します．
    /// </summary>
    public static List<SetlistItem> BuildSetlistItems(
        IEnumerable<SetlistItemRequest> requests,
        IReadOnlySet<int> validSongIds)
    {
        var items = new List<SetlistItem>();
        var index = 0;

        foreach (var req in requests)
        {
            var sortOrder = index + 1;
            var defaultTrigger = sortOrder == 1 ? "音先" : "連続";
            var trigger = string.IsNullOrWhiteSpace(req.TriggerType)
                ? defaultTrigger
                : req.TriggerType.Trim();

            var track = string.IsNullOrWhiteSpace(req.Track)
                ? "1"
                : req.Track.Trim();

            var songId = req.SongId.HasValue && validSongIds.Contains(req.SongId.Value)
                ? req.SongId
                : null;

            items.Add(new SetlistItem
            {
                SortOrder = sortOrder,
                SongId = songId,
                Title = req.Title.Trim(),
                TimeText = req.TimeText.Trim(),
                Track = track,
                TriggerType = trigger,
                AudioRequest = (req.AudioRequest ?? string.Empty).Trim(),
                LightingRequest = (req.LightingRequest ?? string.Empty).Trim()
            });

            index++;
        }

        return items;
    }
}
