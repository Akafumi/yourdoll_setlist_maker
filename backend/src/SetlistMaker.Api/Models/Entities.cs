namespace SetlistMaker.Api.Models;

/// <summary>
/// 持ち曲 (デフォルト曲マスタ) エンティティ．
/// </summary>
public sealed class Song
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public string AudioRequest { get; set; } = string.Empty;
    public string LightingRequest { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<SetlistItem> SetlistItems { get; set; } = new List<SetlistItem>();
}

/// <summary>
/// アプリ全体で利用するデフォルト設定エンティティ (単一レコード id = 1)．
/// </summary>
public sealed class AppSetting
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;
    public string DefaultArtistName { get; set; } = "ゆあどーる";
    public string DefaultMemberCount { get; set; } = "4人";
    public string DefaultMicCount { get; set; } = "4本";
    public string DefaultNotes { get; set; } = "ゆあどーるです！\n本日はよろしくお願いいたします！";
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// セットリスト基本情報エンティティ．
/// </summary>
public sealed class Setlist
{
    public int Id { get; set; }
    public string EventName { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public string PerformanceDuration { get; set; } = string.Empty;
    public string ArtistName { get; set; } = string.Empty;
    public string MemberCount { get; set; } = string.Empty;
    public string MicCount { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<SetlistItem> Items { get; set; } = new List<SetlistItem>();
}

/// <summary>
/// セットリスト明細エンティティ．曲マスタの変更に左右されないようスナップショットを保持します．
/// </summary>
public sealed class SetlistItem
{
    public int Id { get; set; }
    public int SetlistId { get; set; }
    public int SortOrder { get; set; }
    public int? SongId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string TimeText { get; set; } = string.Empty;
    public string Track { get; set; } = "1";
    public string TriggerType { get; set; } = string.Empty;
    public string AudioRequest { get; set; } = string.Empty;
    public string LightingRequest { get; set; } = string.Empty;

    public Setlist? Setlist { get; set; }
    public Song? Song { get; set; }
}
