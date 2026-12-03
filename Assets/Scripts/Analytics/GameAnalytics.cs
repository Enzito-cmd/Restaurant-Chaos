using System;
using System.Collections.Generic;
using RestaurantChaos.Clients;
using Unity.Services.Analytics;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.UnityConsent;
using Random = UnityEngine.Random;

public static class GameAnalytics
{
    private const string ConsentKey = "AnalyticsConsent";
    private const string VolumeSentKey = "AnalyticsVolumeSent";
    private const string EditorEnvironment = "development";
    private const string NoDish = "Ninguno";

    private static bool isReady;
    private static int level;
    private static int levelId;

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

    public static void StartLevel(int newLevel)
    {
        level = newLevel;
        levelId = Random.Range(1, int.MaxValue);
    }

    public static void ClientServed(ClientBase client)
    {
        ClientFinished(client, "Servido");
    }

    public static void ClientLeft(ClientBase client)
    {
        ClientFinished(client, "Salio");
    }

    public static void ClientExpelled(ClientBase client)
    {
        ClientFinished(client, "Echado");
    }

    public static void DishTrashed(ItemType item)
    {
        string dish = DishName(item);

        if (dish == NoDish) return;

        RecordInLevel("TirarBasura", new Dictionary<string, object> { { "Plato", dish } });
    }

    public static void DishLost(ItemType item)
    {
        RecordInLevel("PerderMinijuego", new Dictionary<string, object> { { "Plato", DishName(item) } });
    }

    public static void ConfigurationClosed(float master, float music, float sound)
    {
        if (!HasConsent || PlayerPrefs.HasKey(VolumeSentKey)) return;

        PlayerPrefs.SetInt(VolumeSentKey, 1);

        Record("TerminarConfiguracion", new Dictionary<string, object>
        {
            { "VolumenGeneral", master },
            { "VolumenMusica", music },
            { "VolumenSFX", sound }
        });
    }

    private static void ClientFinished(ClientBase client, string result)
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

        RecordInLevel("ClienteTerminado", new Dictionary<string, object>
        {
            { "TipoCliente", clientType },
            { "Plato", DishName(dish) },
            { "NumeroMesa", client.TableNumber },
            { "PacienciaRestante", client.Patience.NormalizedFill },
            { "Resultado", result }
        });
    }

    private static string DishName(ItemType item)
    {
        if (item == ItemType.WokRice) return "WokRice";
        if (item == ItemType.BreadedTempura || item == ItemType.FriedTempura) return "Tempuras";

        return NoDish;
    }

    private static void RecordInLevel(string eventName, Dictionary<string, object> data)
    {
        if (level <= 0) return;

        data.Add("IdPartida", levelId);
        data.Add("Nivel", level);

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
