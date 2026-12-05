using System;
using System.Collections.Generic;
using RestaurantChaos.Clients;
using Unity.Services.Analytics;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.UnityConsent;

public static class GameAnalytics
{
    private const string ConsentKey = "AnalyticsConsent";
    private const string VolumeSentKey = "AnalyticsVolumeSent";
    private const string LevelPlayedKey = "AnalyticsLevelPlayed";
    private const string EditorEnvironment = "development";
    private const string NoDish = "None";

    private static bool isReady;
    private static bool isFirstAttempt;
    private static int level;

    public static bool HasAnsweredConsent => PlayerPrefs.HasKey(ConsentKey);

    private static bool HasConsent => PlayerPrefs.GetInt(ConsentKey) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static async void Initialize()
    {
        isReady = false;
        level = 0;

        InitializationOptions options = new InitializationOptions();

        if (Application.isEditor)
        {
            options.SetEnvironmentName(EditorEnvironment);
        }

        await UnityServices.InitializeAsync(options);

        isReady = true;
        Application.quitting += () => isReady = false;

        ApplyConsent();
    }

    public static void SetConsent(bool accepted)
    {
        PlayerPrefs.SetInt(ConsentKey, Convert.ToInt32(accepted));
        PlayerPrefs.Save();

        ApplyConsent();
    }

    public static void SetLevel(int newLevel)
    {
        level = newLevel;
    }

    public static void LevelStarted()
    {
        if (level <= 0) return;

        string key = LevelPlayedKey + level;
        isFirstAttempt = !PlayerPrefs.HasKey(key);

        if (HasConsent)
        {
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        RecordInLevel("LevelStarted", new Dictionary<string, object>());
    }

    public static void ClientServed(ClientBase client)
    {
        ClientLeft(client, "Served");
    }

    public static void ClientGaveUp(ClientBase client)
    {
        ClientLeft(client, "GaveUp");
    }

    public static void ClientExpelled(ClientBase client)
    {
        ClientLeft(client, "Expelled");
    }

    public static void DishTrashed(ItemType item)
    {
        string dish = DishName(item);

        if (dish == NoDish) return;

        RecordInLevel("DishTrashed", new Dictionary<string, object> { { "Dish", dish } });
    }

    public static void MinigameLost(ItemType item)
    {
        RecordInLevel("MinigameLost", new Dictionary<string, object> { { "Dish", DishName(item) } });
    }

    public static void SettingsClosed(float master, float music, float sfx)
    {
        if (!HasConsent || PlayerPrefs.HasKey(VolumeSentKey)) return;

        PlayerPrefs.SetInt(VolumeSentKey, 1);
        PlayerPrefs.Save();

        Record("SettingsClosed", new Dictionary<string, object>
        {
            { "MasterVolume", master },
            { "MusicVolume", music },
            { "SfxVolume", sfx }
        });
    }

    private static void ClientLeft(ClientBase client, string result)
    {
        string clientType = "Normal";
        ItemType dish = ItemType.None;

        if (client is YakuzaClient)
        {
            clientType = "Yakuza";
        }

        if (client.ChosenMeal != null)
        {
            dish = client.ChosenMeal.itemType;
        }

        RecordInLevel("ClientLeft", new Dictionary<string, object>
        {
            { "ClientType", clientType },
            { "Dish", DishName(dish) },
            { "TableNumber", client.TableNumber },
            { "PatienceLeft", client.Patience.NormalizedFill },
            { "Result", result }
        });
    }

    private static string DishName(ItemType item)
    {
        if (item == ItemType.WokRice) return "WokRice";
        if (item == ItemType.BreadedTempura || item == ItemType.FriedTempura) return "Tempura";

        return NoDish;
    }

    private static void RecordInLevel(string eventName, Dictionary<string, object> data)
    {
        if (level <= 0) return;

        data.Add("LevelNumber", level);
        data.Add("FirstAttempt", isFirstAttempt);

        Record(eventName, data);
    }

    private static void Record(string eventName, Dictionary<string, object> data)
    {
        if (Application.isEditor)
        {
            Debug.Log($"[Analytics] {eventName} {string.Join(" ", data)}");
        }

        if (!isReady) return;

        CustomEvent customEvent = new CustomEvent(eventName);

        foreach (KeyValuePair<string, object> pair in data)
        {
            customEvent.Add(pair.Key, pair.Value);
        }

        AnalyticsService.Instance.RecordEvent(customEvent);
        AnalyticsService.Instance.Flush();
    }

    private static void ApplyConsent()
    {
        if (!isReady || !HasAnsweredConsent) return;

        ConsentState state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = ConsentStatus.Denied;

        if (HasConsent)
        {
            state.AnalyticsIntent = ConsentStatus.Granted;
        }

        EndUserConsent.SetConsentState(state);
    }
}
