using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using EncloseHorseSolver.Core.Models;

namespace EncloseHorseSolver.Core.Services;

public class HorseClient
{
    private readonly HttpClient _client;
    private readonly string _configPath;
    private Config _config = null!;

    public HorseClient(string configPath = "config.json")
    {
        _client = new HttpClient { BaseAddress = new Uri("https://enclosehorse.com/api/") };
        _configPath = Path.Combine(Environment.CurrentDirectory, configPath);
        LoadConfig();
    }

    private void LoadConfig()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                _config = JsonSerializer.Deserialize<Config>(json) ?? new Config();
            }
            catch
            {
                _config = new Config();
            }
        }
        else
        {
            _config = new Config();
        }

        if (string.IsNullOrEmpty(_config.PlayerId))
        {
            _config.PlayerId = Guid.NewGuid().ToString("N").Substring(0, 16);
            SaveConfig();
        }
    }

    private void SaveConfig()
    {
        var json = JsonSerializer.Serialize(_config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }

    public string? PlayerId => _config.PlayerId;
    public string? PlayerName => _config.PlayerName;

    public void SetPlayerName(string name)
    {
        _config.PlayerName = name;
        SaveConfig();
    }

    public void SetPlayerId(string id)
    {
        _config.PlayerId = id;
        SaveConfig();
    }

    public async Task<DailyPuzzle?> FetchDailyAsync(string dateStr)
    {
        try
        {
            return await _client.GetFromJsonAsync<DailyPuzzle>($"daily/{dateStr}");
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine($"Error fetching daily puzzle: {e.Message}");
            return null;
        }
    }

    public async Task<DailyPuzzle?> FetchLevelAsync(string levelId)
    {
        try
        {
            return await _client.GetFromJsonAsync<DailyPuzzle>($"levels/{levelId}");
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine($"Error fetching level {levelId}: {e.Message}");
            return null;
        }
    }

    public async Task<CommunityPage?> FetchCommunityPageAsync(int page)
    {
        try
        {
            return await _client.GetFromJsonAsync<CommunityPage>($"community/levels?sort=newest&period=all&limit=24&page={page}");
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error fetching community page {page}: {e.Message}");
            return null;
        }
    }

    public async Task<SubmitResult?> SubmitSolutionAsync(string levelId, List<int> wallIndices)
    {
        var request = new
        {
            walls = wallIndices,
            name = _config.PlayerName
        };

        var message = new HttpRequestMessage(HttpMethod.Post, $"levels/{levelId}/submit");
        message.Content = JsonContent.Create(request);
        if (_config.PlayerId != null)
        {
            message.Headers.Add("x-player-id", _config.PlayerId);
        }

        try
        {
            var response = await _client.SendAsync(message);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<SubmitResult>();
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error submitting solution: {e.Message}");
            return null;
        }
    }
}
