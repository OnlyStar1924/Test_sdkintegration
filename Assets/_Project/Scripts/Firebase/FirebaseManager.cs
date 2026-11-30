using System;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    public bool IsInitialized { get; private set; }

    public event Action<bool, string> OnInitializationCompleted;
    public event Action<string> OnEventLogged;

    private FirebaseApp firebaseApp;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Initialize();
    }

    private void Initialize()
    {
#if UNITY_EDITOR
        IsInitialized = true;
        Debug.Log("[Firebase][Editor Mock] Initialization succeeded.");
        OnInitializationCompleted?.Invoke(true, "Firebase Editor Mock Ready.");
#elif UNITY_ANDROID
        FirebaseApp.CheckAndFixDependenciesAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    HandleFailure(task.Exception?.ToString() ?? "Initialization canceled.");
                    return;
                }

                if (task.Result != DependencyStatus.Available)
                {
                    HandleFailure($"Dependency status: {task.Result}");
                    return;
                }

                firebaseApp = FirebaseApp.DefaultInstance;
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);

                IsInitialized = true;
                Debug.Log("[Firebase] Initialization succeeded.");

                LogEvent("firebase_initialized");
                OnInitializationCompleted?.Invoke(true, "Firebase initialized.");
            });
#else
        HandleFailure("Firebase is configured for Android only.");
#endif
    }

    public void LogEvent(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            Debug.LogWarning("[Firebase] Event name is empty.");
            return;
        }

        if (!IsInitialized)
        {
            Debug.LogWarning($"[Firebase] Cannot log '{eventName}': Firebase is not initialized.");
            return;
        }

#if UNITY_EDITOR
        Debug.Log($"[Firebase][Editor Mock] Event simulated: {eventName}");
        OnEventLogged?.Invoke(eventName);
#elif UNITY_ANDROID
        FirebaseAnalytics.LogEvent(eventName);
        Debug.Log($"[Firebase] Event submitted: {eventName}");
        OnEventLogged?.Invoke(eventName);
#else
        Debug.LogWarning($"[Firebase] Analytics is not supported on this platform: {eventName}");
#endif
    }

    private void HandleFailure(string error)
    {
        IsInitialized = false;
        Debug.LogError($"[Firebase] Initialization failed: {error}");
        OnInitializationCompleted?.Invoke(false, error);
    }
}
