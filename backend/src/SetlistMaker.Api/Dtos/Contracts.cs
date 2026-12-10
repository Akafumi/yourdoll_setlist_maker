using System.ComponentModel.DataAnnotations;

namespace SetlistMaker.Api.Dtos;

public sealed record SongResponse(
    int Id,
    string Title,
    string TimeText,
    string AudioRequest,
    string LightingRequest,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record SongUpsertRequest(
    [property: Required(ErrorMessage = "タイトルは必須です．")]
    [property: MaxLength(200, ErrorMessage = "タイトルは200文字以内で入力してください．")]
    string Title,
    [property: Required(ErrorMessage = "TIMEは必須です．")]
    [property: MaxLength(20, ErrorMessage = "TIMEは20文字以内で入力してください．")]
    string TimeText,
    string? AudioRequest,
    string? LightingRequest);

public sealed record AppSettingResponse(
    string DefaultArtistName,
    string DefaultMemberCount,
    string DefaultMicCount,
    string DefaultNotes,
    DateTimeOffset UpdatedAt);

public sealed record AppSettingUpdateRequest(
    [property: Required(ErrorMessage = "デフォルトのアーティスト名は必須です．")]
    [property: MaxLength(200)]
    string DefaultArtistName,
    [property: Required(ErrorMessage = "デフォルトのメンバー数は必須です．")]
    [property: MaxLength(50)]
    string DefaultMemberCount,
    [property: Required(ErrorMessage = "デフォルトのマイク本数は必須です．")]
    [property: MaxLength(50)]
    string DefaultMicCount,
    string? DefaultNotes);

public sealed record SetlistItemRequest(
    int? SongId,
    [property: Required(ErrorMessage = "曲タイトルは必須です．")]
    [property: MaxLength(200)]
    string Title,
    [property: Required(ErrorMessage = "TIMEは必須です．")]
    [property: MaxLength(20)]
    string TimeText,
    [property: MaxLength(50)]
    string? Track,
    [property: MaxLength(50)]
    string? TriggerType,
    string? AudioRequest,
    string? LightingRequest);

public sealed record SetlistItemResponse(
    int Id,
    int SortOrder,
    int? SongId,
    string Title,
    string TimeText,
    string Track,
    string TriggerType,
    string AudioRequest,
    string LightingRequest);

public sealed record SetlistSummaryResponse(
    int Id,
    string EventName,
    string Venue,
    DateOnly EventDate,
    string PerformanceDuration,
    string ArtistName,
    int ItemCount,
    DateTimeOffset UpdatedAt);

public sealed record SetlistDetailResponse(
    int Id,
    string EventName,
    string Venue,
    DateOnly EventDate,
    string PerformanceDuration,
    string ArtistName,
    string MemberCount,
    string MicCount,
    string Notes,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<SetlistItemResponse> Items);

public sealed record SetlistUpsertRequest(
    [property: Required(ErrorMessage = "イベント名は必須です．")]
    [property: MaxLength(300)]
    string EventName,
    [property: Required(ErrorMessage = "会場は必須です．")]
    [property: MaxLength(200)]
    string Venue,
    [property: Required(ErrorMessage = "出演日は必須です．")]
    DateOnly EventDate,
    [property: Required(ErrorMessage = "演奏時間は必須です．")]
    [property: MaxLength(50)]
    string PerformanceDuration,
    [property: Required(ErrorMessage = "アーティスト名は必須です．")]
    [property: MaxLength(200)]
    string ArtistName,
    [property: Required(ErrorMessage = "メンバー数は必須です．")]
    [property: MaxLength(50)]
    string MemberCount,
    [property: Required(ErrorMessage = "マイク本数は必須です．")]
    [property: MaxLength(50)]
    string MicCount,
    string? Notes,
    IReadOnlyList<SetlistItemRequest> Items);
