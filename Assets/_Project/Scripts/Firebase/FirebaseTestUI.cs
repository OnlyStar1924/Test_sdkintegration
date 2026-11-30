using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FirebaseTestUI : MonoBehaviour
{
    [Header("Firebase UI")]
    [SerializeField] private Button Btn_TestAnalytics;
    [SerializeField] private TMP_Text txt_Status;
    [SerializeField] private TMP_Text txt_LastEvent;

    [Header("Test Event")]
    [SerializeField] private string testEventName = "sdk_test_event";

    private void Start()
    {
        if (Btn_TestAnalytics != null)
            Btn_TestAnalytics.onClick.AddListener(OnTestAnalyticsClicked);

        FirebaseManager manager = FirebaseManager.Instance;

        if (manager == null)
        {
            SetStatus("Firebase Manager Missing");
            SetButtonInteractable(false);
            return;
        }

        manager.OnInitializationCompleted += HandleInitializationCompleted;
        manager.OnEventLogged += HandleEventLogged;

        if (manager.IsInitialized)
        {
            HandleInitializationCompleted(
                true,
                Application.isEditor ? "Firebase Editor Mock Ready." : "Firebase Ready."
            );
        }
        else
        {
            SetStatus("Firebase Initializing...");
            SetButtonInteractable(false);
        }
    }

    private void OnTestAnalyticsClicked()
    {
        FirebaseManager.Instance?.LogEvent(testEventName);
    }

    private void HandleInitializationCompleted(bool success, string message)
    {
        SetStatus(message);
        SetButtonInteractable(success);
    }

    private void HandleEventLogged(string eventName)
    {
        if (txt_LastEvent != null)
            txt_LastEvent.text = $"Last Event: {eventName}";
    }

    private void SetStatus(string message)
    {
        if (txt_Status != null)
            txt_Status.text = message;
    }

    private void SetButtonInteractable(bool interactable)
    {
        if (Btn_TestAnalytics != null)
            Btn_TestAnalytics.interactable = interactable;
    }

    private void OnDestroy()
    {
        if (Btn_TestAnalytics != null)
            Btn_TestAnalytics.onClick.RemoveListener(OnTestAnalyticsClicked);

        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnInitializationCompleted -= HandleInitializationCompleted;
            FirebaseManager.Instance.OnEventLogged -= HandleEventLogged;
        }
    }
}
