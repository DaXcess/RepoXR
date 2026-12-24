using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using BepInEx;
using Newtonsoft.Json;

namespace RepoXR;

public static class Crowdin
{
    private const string BASE_URL = "https://api.crowdin.com/api/v2";
    private const string PROJECT_ID = "932931";

    private static readonly HttpClient Http = new();

    public static void SetupLocaleOverride(string languageId, string apiKey)
    {
        Dictionary<string, string> map;

        try
        {
            map = DownloadLanguageStrings(languageId, apiKey);
        }
        catch (HttpRequestException ex)
        {
            Logger.LogError(ex.Message);
            return;
        }
        catch (Exception ex)
        {
            Logger.LogError($"Failed to set up test locale: {ex.Message}");
            return;
        }

        var outputPath = Path.Join(Paths.GameRootPath, @"REPO_Data\StreamingAssets\Localizations\RepoXR.tsv");

        using var outputFile = File.CreateText(outputPath);
        foreach (var (key, str) in map)
        {
            outputFile.WriteLine($"{key}\t{str}");
        }

        Logger.LogInfo($"Custom translations for {languageId} have been downloaded");
    }

    private static Dictionary<string, string> DownloadLanguageStrings(string languageId, string apiKey)
    {
        var request = new HttpRequestMessage
        {
            Method = HttpMethod.Post,
            RequestUri = new Uri($"{BASE_URL}/projects/{PROJECT_ID}/translations/exports"),
            Headers =
            {
                { "Authorization", $"Bearer {apiKey}" }
            },
            Content = new StringContent(JsonConvert.SerializeObject(new
            {
                targetLanguageId = languageId,
                format = "crowdin-json"
            }), Encoding.UTF8, "application/json")
        };
        var response = Http.SendAsync(request).Result;

        if (response.StatusCode != HttpStatusCode.OK)
            throw new HttpRequestException($"Exporting language '{languageId}' failed: {response.StatusCode}");

        if (response.StatusCode == HttpStatusCode.NoContent)
            return [];

        var body = response.Content.ReadAsStringAsync().Result;
        var data = JsonConvert.DeserializeObject<Response<ExportLanguageResponse>>(body);

        var content = Http.GetStringAsync(data.data.url).Result;
        var map = JsonConvert.DeserializeObject<Dictionary<string, string>>(content);

        return map ?? throw new HttpRequestException("Exported language file contains invalid content");
    }

    [Serializable]
    private struct Response<T>
    {
        public T data;
    }

    [Serializable]
    private struct ExportLanguageResponse
    {
        public string url;
        public string expireIn;
    }
}