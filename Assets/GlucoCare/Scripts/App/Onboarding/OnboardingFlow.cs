using System;
using System.Collections;
using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Onboarding
{
    /// <summary>
    /// First-launch flow: splash → language → three welcome pages → medical disclaimer (must be
    /// acknowledged) → optional account step (local-only; sign-in comes in a later phase).
    /// </summary>
    public sealed class OnboardingFlow : MonoBehaviour
    {
        public enum Step { Splash, Language, Welcome, Disclaimer, Account }

        [SerializeField] ModalDialog dialog;
        [SerializeField] float splashSeconds = 1.6f;

        [Header("Steps")]
        [SerializeField] GameObject splash;
        [SerializeField] Button splashButton;
        [SerializeField] GameObject language;
        [SerializeField] ChoiceChips languageChips;   // 0 = English, 1 = Arabic
        [SerializeField] Button languageContinue;
        [SerializeField] GameObject welcome;
        [SerializeField] IconTile welcomeIcon;
        [SerializeField] TMP_Text welcomeTitle;
        [SerializeField] TMP_Text welcomeBody;
        [SerializeField] TMP_Text welcomeStep;
        [SerializeField] Image[] welcomeDots = Array.Empty<Image>();
        [SerializeField] Button welcomeBack;
        [SerializeField] Button welcomeNext;
        [SerializeField] GameObject disclaimer;
        [SerializeField] ChoiceChips disclaimerAck;   // single multi-select chip
        [SerializeField] GameObject disclaimerError;
        [SerializeField] Button disclaimerContinue;
        [SerializeField] Button disclaimerBack;
        [SerializeField] GameObject account;
        [SerializeField] Button accountOptions;
        [SerializeField] Button accountContinue;
        [SerializeField] ScrollRect[] scrolls = Array.Empty<ScrollRect>();

        static readonly (IconId icon, Category category, string key)[] Pages =
        {
            (IconId.List, Category.Glucose, "welcome.1"),
            (IconId.Home, Category.Neutral, "welcome.2"),
            (IconId.Person, Category.Medication, "welcome.3"),
        };

        Action openAccount;
        Coroutine splashTimer;
        int page;

        public Step Current { get; private set; }
        public bool IsOpen => dialog.IsOpen;
        public event Action Completed;

        // Test hooks (Play-mode QC drives these real controls).
        public Button SplashButton => splashButton;
        public ChoiceChips LanguageChips => languageChips;
        public Button LanguageContinue => languageContinue;
        public Button WelcomeNext => welcomeNext;
        public Button WelcomeBack => welcomeBack;
        public ChoiceChips DisclaimerAck => disclaimerAck;
        public Button DisclaimerContinue => disclaimerContinue;
        public Button AccountOptions => accountOptions;
        public Button AccountContinue => accountContinue;
        public int WelcomePage => page;

        public void Initialize(Action openAccountOptions)
        {
            openAccount = openAccountOptions;
            splashButton.onClick.AddListener(() => Show(Step.Language));
            languageChips.SelectionChanged += OnLanguagePicked;
            languageContinue.onClick.AddListener(() => { page = 0; Show(Step.Welcome); });
            welcomeBack.onClick.AddListener(() => { if (page == 0) Show(Step.Language); else { page--; RenderWelcome(); } });
            welcomeNext.onClick.AddListener(() => { if (page >= Pages.Length - 1) Show(Step.Disclaimer); else { page++; RenderWelcome(); } });
            disclaimerAck.MaskChanged += _ => disclaimerError.SetActive(false);
            disclaimerContinue.onClick.AddListener(OnDisclaimerContinue);
            disclaimerBack.onClick.AddListener(() => { page = Pages.Length - 1; Show(Step.Welcome); });
            accountOptions.onClick.AddListener(() => openAccount?.Invoke());
            accountContinue.onClick.AddListener(Finish);
            Strings.LanguageChanged += OnLanguageChanged;
            ThemeManager.ThemeChanged += OnThemeChanged;
        }

        void OnDestroy()
        {
            Strings.LanguageChanged -= OnLanguageChanged;
            ThemeManager.ThemeChanged -= OnThemeChanged;
        }

        void OnThemeChanged(ThemeTokens _) { if (dialog.IsOpen && Current == Step.Welcome) RenderWelcome(); }

        void OnLanguageChanged()
        {
            if (!dialog.IsOpen) return;
            if (Current == Step.Welcome) RenderWelcome();
            Mirror();
        }

        /// <summary>Starts at the splash. On first launch nothing behind it is reachable until the disclaimer is acknowledged.</summary>
        public void Begin()
        {
            page = 0;
            languageChips.Select(Strings.Language == Languages.Arabic.Code ? 1 : 0, notify: false);
            disclaimerAck.SetMask(OnboardingPreference.DisclaimerAcknowledgedUtc.HasValue ? 1 : 0);
            dialog.Show();
            Show(Step.Splash);
        }

        public void Show(Step step)
        {
            Current = step;
            splash.SetActive(step == Step.Splash);
            language.SetActive(step == Step.Language);
            welcome.SetActive(step == Step.Welcome);
            disclaimer.SetActive(step == Step.Disclaimer);
            account.SetActive(step == Step.Account);
            disclaimerError.SetActive(false);
            if (step == Step.Welcome) RenderWelcome();
            foreach (var s in scrolls) if (s != null) s.verticalNormalizedPosition = 1f;

            if (splashTimer != null) StopCoroutine(splashTimer);
            splashTimer = step == Step.Splash ? StartCoroutine(SplashTimer()) : null;
            Mirror();
        }

        IEnumerator SplashTimer()
        {
            // Unscaled real time; the splash is static (no animation), so reduce motion needs nothing extra.
            yield return new WaitForSecondsRealtime(splashSeconds);
            splashTimer = null;
            if (Current == Step.Splash) Show(Step.Language);
        }

        void OnLanguagePicked(int index)
        {
            var info = index == 1 ? Languages.Arabic : Languages.English;
            LanguagePreference.Save(info.Code);
            Strings.SetLanguage(info);
        }

        void RenderWelcome()
        {
            var p = Pages[Mathf.Clamp(page, 0, Pages.Length - 1)];
            welcomeIcon.Category = p.category;
            welcomeIcon.SetIcon(DesignSystemSettings.Instance.Shapes.GetIcon(p.icon));
            welcomeTitle.text = Strings.Get(p.key + ".title");
            welcomeBody.text = Strings.Get(p.key + ".body");
            welcomeStep.text = Strings.Format("onboarding.step", page + 1, Pages.Length);
            var tokens = ThemeManager.Current;
            for (int i = 0; i < welcomeDots.Length; i++)
            {
                welcomeDots[i].color = tokens.Get(i == page ? ColorToken.Accent : ColorToken.BorderStrong);
                welcomeDots[i].rectTransform.sizeDelta = new Vector2(i == page ? DesignTokens.Dp(24) : DesignTokens.Dp(8), DesignTokens.Dp(8));
            }
        }

        void OnDisclaimerContinue()
        {
            if ((disclaimerAck.SelectedMask & 1) == 0)
            {
                disclaimerError.SetActive(true);
                return;
            }
            OnboardingPreference.AcknowledgeDisclaimer(DateTime.UtcNow);
            Show(Step.Account);
        }

        public void Finish()
        {
            if (!OnboardingPreference.DisclaimerAcknowledgedUtc.HasValue) { Show(Step.Disclaimer); return; }
            OnboardingPreference.Complete();
            dialog.Hide();
            Completed?.Invoke();
        }

        void Mirror()
        {
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }
    }
}
