using System.Net;
using System.Net.Http.Json;
using SetlistMaker.Api.Dtos;
using Xunit;

namespace SetlistMaker.Tests;

public sealed class ApiIntegrationTests
{
    [Fact]
    public async Task SongsAndSetlists_EndToEndSnapshotWorkflow_WorksCorrectly()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        // 1. デフォルト設定の初期値確認
        var settings = await client.GetFromJsonAsync<AppSettingResponse>("/api/settings");
        Assert.NotNull(settings);
        Assert.Equal("ゆあどーる", settings!.DefaultArtistName);
        Assert.Equal("4人", settings.DefaultMemberCount);
        Assert.Equal("4本", settings.DefaultMicCount);

        // 2. 持ち曲 (デフォルト曲) 登録
        var createSongRes = await client.PostAsJsonAsync("/api/songs", new SongUpsertRequest(
            "放課後オレンジサイン",
            "4:06",
            "返し大きめでお願いいたします。",
            "オレンジのエモい系"));
        Assert.Equal(HttpStatusCode.Created, createSongRes.StatusCode);
        var createdSong = await createSongRes.Content.ReadFromJsonAsync<SongResponse>();
        Assert.NotNull(createdSong);
        Assert.Equal("04:06", createdSong!.TimeText);

        // 3. 同一曲を2回含みつつ，限定曲も含めたセトリ作成
        var createSetlistRes = await client.PostAsJsonAsync("/api/setlists", new SetlistUpsertRequest(
            "Live A.b.M Vol.4",
            "秋葉原シンフォニア",
            new DateOnly(2026, 10, 17),
            "15分",
            "ゆあどーる",
            "4人",
            "4本",
            "ゆあどーるです！\n本日はよろしくお願いいたします！",
            new[]
            {
                new SetlistItemRequest(createdSong.Id, "放課後オレンジサイン", "04:06", "1", null, "返し大きめでお願いいたします。", "オレンジのエモい系"),
                new SetlistItemRequest(null, "当日限定コラボ曲", "03:45", "2", null, "コラボ用マイク追加", "レインボー"),
                new SetlistItemRequest(createdSong.Id, "放課後オレンジサイン (アンコール)", "04:06", "1", "MC後", "当日限定調整", "オレンジのエモい系")
            }));
        Assert.Equal(HttpStatusCode.Created, createSetlistRes.StatusCode);
        var createdSetlist = await createSetlistRes.Content.ReadFromJsonAsync<SetlistDetailResponse>();
        Assert.NotNull(createdSetlist);
        Assert.Equal(3, createdSetlist!.Items.Count);
        Assert.Equal("音先", createdSetlist.Items[0].TriggerType);
        Assert.Equal("連続", createdSetlist.Items[1].TriggerType);
        Assert.Equal("MC後", createdSetlist.Items[2].TriggerType);

        // 4. マスタ曲を変更・削除しても保存済みセトリのスナップショットは維持される
        var updateSongRes = await client.PutAsJsonAsync($"/api/songs/{createdSong.Id}", new SongUpsertRequest(
            "変更後タイトル",
            "05:00",
            "変更後音響",
            "変更後照明"));
        Assert.Equal(HttpStatusCode.OK, updateSongRes.StatusCode);

        var deleteSongRes = await client.DeleteAsync($"/api/songs/{createdSong.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteSongRes.StatusCode);

        var fetchedSetlist = await client.GetFromJsonAsync<SetlistDetailResponse>($"/api/setlists/{createdSetlist.Id}");
        Assert.NotNull(fetchedSetlist);
        Assert.Equal("放課後オレンジサイン", fetchedSetlist!.Items[0].Title);
        Assert.Equal("04:06", fetchedSetlist.Items[0].TimeText);
        Assert.Null(fetchedSetlist.Items[0].SongId);

        // 5. セトリ更新 (曲順変更・件数変更)
        var updateSetlistRes = await client.PutAsJsonAsync($"/api/setlists/{createdSetlist.Id}", new SetlistUpsertRequest(
            "Live A.b.M Vol.4 改",
            "秋葉原シンフォニア",
            new DateOnly(2026, 10, 17),
            "20分",
            "ゆあどーる",
            "4人",
            "4本",
            "よろしくお願いいたします！",
            new[]
            {
                new SetlistItemRequest(null, "新1曲目", "03:00", "1", null, "", "")
            }));
        Assert.Equal(HttpStatusCode.OK, updateSetlistRes.StatusCode);
        var updatedSetlist = await updateSetlistRes.Content.ReadFromJsonAsync<SetlistDetailResponse>();
        Assert.NotNull(updatedSetlist);
        Assert.Single(updatedSetlist!.Items);
        Assert.Equal("新1曲目", updatedSetlist.Items[0].Title);
        Assert.Equal("音先", updatedSetlist.Items[0].TriggerType);
    }

    [Fact]
    public async Task SongsAndSearch_InvalidInputRejected_AndKeywordSearchWorks()
    {
        await using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        // 必須項目が空の場合は 400 BadRequest となる
        var invalidRes = await client.PostAsJsonAsync("/api/songs", new SongUpsertRequest("", "03:00", "", ""));
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // 登録してキーワード検索できることを確認
        await client.PostAsJsonAsync("/api/songs", new SongUpsertRequest("ういらぶ", "03:33", "返し大きめ", "ピンク"));
        await client.PostAsJsonAsync("/api/songs", new SongUpsertRequest("ぼくらハイタッチ", "03:28", "返し大きめ", "ポップ"));

        var searchResults = await client.GetFromJsonAsync<SongResponse[]>("/api/songs?q=%E3%83%94%E3%83%B3%E3%82%AF");
        Assert.NotNull(searchResults);
        Assert.Single(searchResults!);
        Assert.Equal("ういらぶ", searchResults[0].Title);
    }
}
