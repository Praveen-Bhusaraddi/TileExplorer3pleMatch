using System.Threading.Tasks;
using TileExplorer.Core;
using TileExplorer.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TileExplorer.UI
{
    /// <summary>
    /// Pre-SDK interactive AdMob Test Ad Presenter implementing IAdPresenter.
    /// Shows Google official test ad unit banners and lets testers simulate either full rewarded completion
    /// or early skip without granting rewards. Swap with GoogleMobileAds SDK adapter when GOOGLE_MOBILE_ADS is configured.
    /// </summary>
    public sealed class TestAdOverlayView : MonoBehaviour, IAdPresenter
    {
        public static TestAdOverlayView Current { get; private set; }

        [Header("Test Banner Bar")]
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text bannerUnitLabel;

        [Header("Full-Screen Test Ad Modal")]
        [SerializeField] private GameObject fullScreenModalRoot;
        [SerializeField] private TMP_Text modalTitleLabel;
        [SerializeField] private TMP_Text modalUnitLabel;
        [SerializeField] private TMP_Text modalDescriptionLabel;
        [SerializeField] private Button completeAdButton;
        [SerializeField] private TMP_Text completeAdButtonLabel;
        [SerializeField] private Button skipAdButton;
        [SerializeField] private TMP_Text skipAdButtonLabel;

        private TaskCompletionSource<bool> activeAdCompletion;
        private bool currentAdIsRewarded;

        public string AdapterName => "AdMobTestOverlayPresenter";
        public bool IsFullScreenAdShowing => fullScreenModalRoot != null && fullScreenModalRoot.activeSelf;

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }

            Current = this;
            DontDestroyOnLoad(gameObject);

            if (completeAdButton != null) completeAdButton.onClick.AddListener(HandleCompleteAdClicked);
            if (skipAdButton != null) skipAdButton.onClick.AddListener(HandleSkipAdClicked);

            HideBanner();
            HideFullScreenOverlay();

            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.SetAdPresenter(this);
            }
        }

        private void Start()
        {
            if (MonetizationCoordinator.Current != null)
            {
                MonetizationCoordinator.Current.SetAdPresenter(this);
            }
        }

        private void OnDestroy()
        {
            if (completeAdButton != null) completeAdButton.onClick.RemoveAllListeners();
            if (skipAdButton != null) skipAdButton.onClick.RemoveAllListeners();

            if (Current == this)
            {
                Current = null;
            }
        }

        public void ShowBanner(string adUnitId)
        {
            if (bannerRoot != null)
            {
                bannerRoot.SetActive(true);
            }

            if (bannerUnitLabel != null)
            {
                bannerUnitLabel.text = $"TEST BANNER AD • {adUnitId}";
            }
        }

        public void HideBanner()
        {
            if (bannerRoot != null)
            {
                bannerRoot.SetActive(false);
            }
        }

        public Task<bool> ShowInterstitialAsync(string adUnitId)
        {
            return ShowModalInternalAsync(
                isRewarded: false,
                title: "AdMob Test Interstitial Ad",
                adUnitId: adUnitId,
                description: "Natural break between levels. Live SDK displays Google Mobile Ads interstitial.",
                completeText: "Continue Game",
                showSkip: false);
        }

        public Task<bool> ShowRewardedAsync(string adUnitId, string rewardDescription)
        {
            return ShowModalInternalAsync(
                isRewarded: true,
                title: "AdMob Test Rewarded Video Ad",
                adUnitId: adUnitId,
                description: rewardDescription,
                completeText: "Simulate Ad Completed (Claim)",
                showSkip: true);
        }

        public void SimulateCompleteActiveAdForTests()
        {
            HandleCompleteAdClicked();
        }

        public void SimulateSkipActiveAdForTests()
        {
            HandleSkipAdClicked();
        }

        private Task<bool> ShowModalInternalAsync(
            bool isRewarded,
            string title,
            string adUnitId,
            string description,
            string completeText,
            bool showSkip)
        {
            if (activeAdCompletion != null && !activeAdCompletion.Task.IsCompleted)
            {
                activeAdCompletion.TrySetResult(false);
            }

            currentAdIsRewarded = isRewarded;
            activeAdCompletion = new TaskCompletionSource<bool>();

            if (modalTitleLabel != null) modalTitleLabel.text = title;
            if (modalUnitLabel != null) modalUnitLabel.text = $"Test Unit: {adUnitId}";
            if (modalDescriptionLabel != null) modalDescriptionLabel.text = description;
            if (completeAdButtonLabel != null) completeAdButtonLabel.text = completeText;

            if (skipAdButton != null)
            {
                skipAdButton.gameObject.SetActive(showSkip);
            }

            if (skipAdButtonLabel != null)
            {
                skipAdButtonLabel.text = "Close Early (No Reward)";
            }

            if (fullScreenModalRoot != null)
            {
                fullScreenModalRoot.SetActive(true);
            }

            return activeAdCompletion.Task;
        }

        private void HandleCompleteAdClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            HideFullScreenOverlay();
            activeAdCompletion?.TrySetResult(true);
        }

        private void HandleSkipAdClicked()
        {
            RuntimeServices.Audio.PlaySfx(AudioCueId.UiClick);
            HideFullScreenOverlay();
            activeAdCompletion?.TrySetResult(!currentAdIsRewarded);
        }

        private void HideFullScreenOverlay()
        {
            if (fullScreenModalRoot != null)
            {
                fullScreenModalRoot.SetActive(false);
            }
        }
    }
}
