using GlucoCare.App.Account;
using GlucoCare.App.Onboarding;
using GlucoCare.App.Profile;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Milestone 1 wrap-up: onboarding (splash, language, welcome, disclaimer), account sheet (local-only), Profile tab.</summary>
    static partial class AppSceneBuilder
    {
        /// <summary>Calm information banner: icon + text on the accent tint.</summary>
        static TMP_Text Notice(Transform parent, string key, IconId icon = IconId.Home)
        {
            var banner = Create("Notice", parent);
            HStack(banner, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD)), TextAnchor.UpperLeft);
            Layer(banner.transform, "Fill", Shapes.fillMd, ColorToken.AccentSubtle);
            var iconGo = Create("Icon", banner.transform);
            Fixed(iconGo, Dp(22), Dp(22));
            Image(iconGo, Shapes.GetIcon(icon), ColorToken.AccentText);
            var text = LText(banner.transform, "Text", key, TextStyle.Body, ColorToken.TextPrimary);
            Layout(text.gameObject, preferredWidth: 1, flexibleWidth: 1);
            return text;
        }

        static GameObject Card(Transform parent, string name)
        {
            var card = Create(name, parent);
            VStack(card, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD)));
            Layer(card.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(card.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            return card;
        }

        // ================= Onboarding =================

        static OnboardingFlow BuildOnboarding(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var root = Create("Onboarding", canvas);
            Stretch(root);
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var modal = root.AddComponent<ModalDialog>();
            Image(root, null, ColorToken.Background, raycast: true);
            var safe = Create("SafeArea", root.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();
            var flow = root.AddComponent<OnboardingFlow>();
            Set(flow, "dialog", modal);
            var scrolls = new System.Collections.Generic.List<ScrollRect>();

            Transform Step(string name)
            {
                var step = Create(name, safe.transform);
                Stretch(step);
                var content = ScrollView(step.transform);
                scrolls.Add(step.GetComponentInChildren<ScrollRect>());
                step.SetActive(false);
                return content;
            }

            // Splash: static (no animation), tap or wait to continue.
            var splash = Create("Splash", safe.transform);
            Stretch(splash);
            var splashHit = Image(splash, null, null, raycast: true);
            splashHit.color = Color.clear;
            var splashButton = splash.AddComponent<Button>();
            splashButton.targetGraphic = splashHit;
            splashButton.transition = Selectable.Transition.None;
            var splashStack = Create("Stack", splash.transform);
            Stretch(splashStack);
            VStack(splashStack, Dp(DesignTokens.Spacing.MD), Pad(Gutter), TextAnchor.MiddleCenter, expandWidth: false);
            Tile(splashStack.transform, "Logo", Category.Glucose, IconId.Droplet, 96);
            Text(splashStack.transform, "Name", "GlucoCare", TextStyle.H1, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false);
            LText(splashStack.transform, "Tagline", "onboarding.tagline", TextStyle.BodyLarge, ColorToken.TextSecondary, TextAlignmentOptions.Center);
            LText(splashStack.transform, "Tap", "onboarding.tap", TextStyle.Caption, ColorToken.TextTertiary, TextAlignmentOptions.Center);
            Set(flow, "splash", splash);
            Set(flow, "splashButton", splashButton);

            // Language
            var lang = Step("Language");
            var langIconRow = Create("IconRow", lang);
            HStack(langIconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            Tile(langIconRow.transform, "Icon", Category.Neutral, IconId.Person, 56);
            LText(lang, "Title", "onboarding.language.title", TextStyle.H1, ColorToken.TextPrimary);
            LText(lang, "Body", "onboarding.language.body", TextStyle.BodyLarge, ColorToken.TextSecondary);
            var langChips = Chips(lang, "LanguageChips", new[] { new[] { "language.en" }, new[] { "language.ar" } }, selected: 0);
            var langContinue = Instantiate(lib.buttonPrimary, lang, "Continue");
            SetLabelKey(langContinue, "onboarding.continue");
            Set(flow, "language", lang.parent.parent.parent.gameObject);
            Set(flow, "languageChips", langChips);
            Set(flow, "languageContinue", langContinue.GetComponent<Button>());

            // Welcome pages
            var welcome = Step("Welcome");
            var step = Text(welcome, "Step", "", TextStyle.Caption, ColorToken.TextSecondary);
            var iconRow = Create("IconRow", welcome);
            HStack(iconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            var welcomeIcon = Tile(iconRow.transform, "Icon", Category.Glucose, IconId.List, 72);
            var welcomeTitle = Text(welcome, "Title", "", TextStyle.H1, ColorToken.TextPrimary);
            var welcomeBody = Text(welcome, "Body", "", TextStyle.BodyLarge, ColorToken.TextSecondary);
            var dotsRow = Create("Dots", welcome);
            var dotsLayout = HStack(dotsRow, Dp(6), Pad(0, 0, Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)), TextAnchor.MiddleLeft);
            dotsLayout.childControlWidth = dotsLayout.childControlHeight = false;
            Layout(dotsRow, minHeight: Dp(24));
            var dots = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var dot = Create("Dot" + i, dotsRow.transform);
                Rect(dot).sizeDelta = new Vector2(Dp(8), Dp(8));
                dots[i] = Image(dot, Shapes.fillPill, null);
            }
            var welcomeButtons = Create("Buttons", welcome);
            HStack(welcomeButtons, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleCenter, expandWidth: true);
            var back = Instantiate(lib.buttonSecondary, welcomeButtons.transform, "Back");
            SetLabelKey(back, "onboarding.back");
            back.GetComponent<LayoutElement>().flexibleWidth = 1;
            var next = Instantiate(lib.buttonPrimary, welcomeButtons.transform, "Next");
            SetLabelKey(next, "onboarding.next");
            next.GetComponent<LayoutElement>().flexibleWidth = 1;
            Set(flow, "welcome", welcome.parent.parent.parent.gameObject);
            Set(flow, "welcomeIcon", welcomeIcon);
            Set(flow, "welcomeTitle", welcomeTitle);
            Set(flow, "welcomeBody", welcomeBody);
            Set(flow, "welcomeStep", step);
            SetArray(flow, "welcomeDots", dots);
            Set(flow, "welcomeBack", back.GetComponent<Button>());
            Set(flow, "welcomeNext", next.GetComponent<Button>());

            // Disclaimer (must be acknowledged)
            var disc = Step("Disclaimer");
            var discIconRow = Create("IconRow", disc);
            HStack(discIconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            Tile(discIconRow.transform, "Icon", Category.Neutral, IconId.Alert, 56);
            LText(disc, "Title", "disclaimer.title", TextStyle.H1, ColorToken.TextPrimary);
            LText(disc, "Body", "disclaimer.body", TextStyle.BodyLarge, ColorToken.TextPrimary);
            var ack = Chips(disc, "Acknowledge", new[] { new[] { "disclaimer.ack" } }, selected: 0);
            Set(ack, "multiple", true);
            Set(ack, "selectedMask", 0);
            ack.Refresh();
            var discError = Create("Error", disc);
            HStack(discError, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.UpperLeft);
            var errIcon = Create("Icon", discError.transform);
            Fixed(errIcon, Dp(20), Dp(20));
            Image(errIcon, Shapes.GetIcon(IconId.Alert), ColorToken.StatusLow);
            var errText = LText(discError.transform, "Text", "disclaimer.required", TextStyle.Body, ColorToken.StatusLow);
            Layout(errText.gameObject, preferredWidth: 1, flexibleWidth: 1);
            discError.SetActive(false);
            var discContinue = Instantiate(lib.buttonPrimary, disc, "Continue");
            SetLabelKey(discContinue, "onboarding.continue");
            var discBack = Instantiate(lib.buttonText, disc, "Back");
            SetLabelKey(discBack, "onboarding.back");
            Set(flow, "disclaimer", disc.parent.parent.parent.gameObject);
            Set(flow, "disclaimerAck", ack);
            Set(flow, "disclaimerError", discError);
            Set(flow, "disclaimerContinue", discContinue.GetComponent<Button>());
            Set(flow, "disclaimerBack", discBack.GetComponent<Button>());

            // Account (optional, local-only)
            var acc = Step("Account");
            var accIconRow = Create("IconRow", acc);
            HStack(accIconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            Tile(accIconRow.transform, "Icon", Category.Neutral, IconId.Person, 56);
            LText(acc, "Title", "account.intro.title", TextStyle.H1, ColorToken.TextPrimary);
            LText(acc, "Body", "account.intro.body", TextStyle.BodyLarge, ColorToken.TextSecondary);
            Notice(acc, "account.notice");
            var accContinue = Instantiate(lib.buttonPrimary, acc, "ContinueLocal");
            SetLabelKey(accContinue, "account.continue_local");
            var accOptions = Instantiate(lib.buttonSecondary, acc, "Options");
            SetLabelKey(accOptions, "account.open");
            Set(flow, "account", acc.parent.parent.parent.gameObject);
            Set(flow, "accountOptions", accOptions.GetComponent<Button>());
            Set(flow, "accountContinue", accContinue.GetComponent<Button>());
            SetArray(flow, "scrolls", scrolls.ToArray());
            return flow;
        }

        // ================= Account sheet (local-only) =================

        static AccountSheet BuildAccountSheet(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var p = Sheet(canvas, lib, "AccountSheet", footer: false);
            BindKey(p.title.gameObject, "account.title");
            var content = p.content;
            var notice = Unbound(Notice(content, "account.notice").gameObject); // text depends on configuration

            var form = Create("Form", content);
            VStack(form, Dp(DesignTokens.Spacing.MD), Pad(0));
            var mode = Instantiate(lib.segmentedControl, form.transform, "Mode");
            SetLabelKey(mode.transform.Find("Segment_0").gameObject, "account.sign_in");
            SetLabelKey(mode.transform.Find("Segment_1").gameObject, "account.create");
            Set(mode.GetComponent<SegmentedControl>(), "selectedIndex", 0);
            // Without configuration the fields are dimmed and not editable (set at runtime).
            var fields = Create("Fields", form.transform);
            VStack(fields, Dp(DesignTokens.Spacing.MD), Pad(0));
            var fieldsGroup = fields.AddComponent<CanvasGroup>();
            fieldsGroup.alpha = 0.5f;
            fieldsGroup.interactable = false;
            var nameBlock = Create("NameBlock", fields.transform);
            VStack(nameBlock, 0, Pad(0));
            var name = Field(lib, nameBlock.transform, "Name", "account.name", "account.name");
            nameBlock.SetActive(false);
            var email = Field(lib, fields.transform, "Email", "account.email", "account.email");
            email.contentType = TMP_InputField.ContentType.EmailAddress;
            var password = Field(lib, fields.transform, "Password", "account.password", "account.password");
            password.contentType = TMP_InputField.ContentType.Password;
            var submit = Instantiate(lib.buttonPrimary, form.transform, "Submit");
            var submitLabel = Unbound(submit.transform.Find("Label").gameObject);

            var status = Text(content, "Status", "", TextStyle.Body, ColorToken.TextPrimary);
            status.gameObject.SetActive(false);

            var signedIn = Card(content, "SignedIn");
            var signedInText = Text(signedIn.transform, "Who", "", TextStyle.H3, ColorToken.TextPrimary);
            var syncStatus = Text(signedIn.transform, "Sync", "", TextStyle.Body, ColorToken.TextSecondary);
            var syncNow = Instantiate(lib.buttonPrimary, signedIn.transform, "SyncNow");
            SetLabelKey(syncNow, "account.sync_now");
            var signOut = Instantiate(lib.buttonText, signedIn.transform, "SignOut");
            SetLabelKey(signOut, "account.sign_out");
            signedIn.SetActive(false);

            var local = Instantiate(lib.buttonSecondary, content, "ContinueLocal");
            SetLabelKey(local, "account.continue_local");

            var sheet = p.root.AddComponent<AccountSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "close", p.close);
            Set(sheet, "notice", notice);
            Set(sheet, "formBlock", form);
            Set(sheet, "modeControl", mode.GetComponent<SegmentedControl>());
            Set(sheet, "fieldsGroup", fieldsGroup);
            Set(sheet, "nameField", nameBlock);
            Set(sheet, "nameInput", name);
            Set(sheet, "emailInput", email);
            Set(sheet, "passwordInput", password);
            Set(sheet, "submit", submit.GetComponent<Button>());
            Set(sheet, "submitLabel", submitLabel);
            Set(sheet, "status", status);
            Set(sheet, "signedInBlock", signedIn);
            Set(sheet, "signedInText", signedInText);
            Set(sheet, "syncStatus", syncStatus);
            Set(sheet, "syncNow", syncNow.GetComponent<Button>());
            Set(sheet, "signOut", signOut.GetComponent<Button>());
            Set(sheet, "continueLocal", local.GetComponent<Button>());
            return sheet;
        }

        // ================= Care team =================

        static GameObject BuildCareShareRow(ComponentPrefabBuilder.Library lib)
        {
            var go = RowShell("CareShareRow");
            Leading(go, IconId.Person, Category.Neutral);
            var (title, subtitle) = Texts(go);
            var texts = title.transform.parent;
            var statusLabel = Text(texts, "Status", "", TextStyle.LabelSmallStrong, ColorToken.AccentText);
            var revoke = Instantiate(lib.buttonText, texts, "Revoke");
            SetLabelKey(revoke, "care.revoke");
            Set(revoke.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);
            var divider = Divider(go);
            var view = go.AddComponent<GlucoCare.App.CareTeam.CareShareRowView>();
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "statusLabel", statusLabel);
            Set(view, "revoke", revoke.GetComponent<Button>());
            Set(view, "divider", divider);
            return go;
        }

        static GlucoCare.App.CareTeam.CareTeamScreen BuildCareTeamScreen(Transform canvas, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var p = Sheet(canvas, lib, "CareTeamScreen", footer: false);
            BindKey(p.title.gameObject, "care.title");
            var content = p.content;
            Notice(content, "care.notice", IconId.Person);
            var invite = Instantiate(lib.buttonPrimary, content, "Invite");
            SetLabelKey(invite, "care.invite");
            var list = Group(content, "Group_Shares");
            var empty = LText(content, "Empty", "care.empty", TextStyle.Body, ColorToken.TextSecondary);
            SectionTitle(content, "History", "care.history", Category.Neutral, IconId.List);
            var historyCard = Card(content, "Card_History");
            var history = Text(historyCard.transform, "History", "", TextStyle.Caption, ColorToken.TextSecondary);

            var screen = p.root.AddComponent<GlucoCare.App.CareTeam.CareTeamScreen>();
            Set(screen, "sheet", p.modal);
            Set(screen, "close", p.close);
            Set(screen, "invite", invite.GetComponent<Button>());
            Set(screen, "list", (RectTransform)list);
            Set(screen, "rowPrefab", rows.careRow.GetComponent<GlucoCare.App.CareTeam.CareShareRowView>());
            Set(screen, "empty", empty.gameObject);
            Set(screen, "history", history);
            return screen;
        }

        static GlucoCare.App.CareTeam.CareInviteSheet BuildCareInviteSheet(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var p = Sheet(canvas, lib, "CareInviteSheet", footer: true);
            BindKey(p.title.gameObject, "care.invite");
            SetLabelKey(p.save.gameObject, "care.invite.save");
            var content = p.content;

            Label(content, "care.invite.method");
            var method = Instantiate(lib.segmentedControl, content, "Method");
            SetLabelKey(method.transform.Find("Segment_0").gameObject, "care.invite.by_code");
            SetLabelKey(method.transform.Find("Segment_1").gameObject, "care.invite.by_email");
            Set(method.GetComponent<SegmentedControl>(), "selectedIndex", 0);
            var value = Field(lib, content, "Value", "care.invite.code", "care.invite.value.placeholder", characterLimit: 80);
            var valueLabel = Unbound(value.transform.parent.Find("Label").gameObject);

            var scopeBlock = Create("Scopes", content);
            VStack(scopeBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(scopeBlock.transform, "care.invite.scopes");
            var scopes = Chips(scopeBlock.transform, "ScopeChips", new[]
            {
                new[] { "care.scope.glucose" }, new[] { "care.scope.meds" }, new[] { "care.scope.meals", "care.scope.activity" }, new[] { "care.scope.reports" }
            }, selected: 0);
            Set(scopes, "multiple", true);
            Set(scopes, "selectedMask", 1);
            scopes.Refresh();

            var durBlock = Create("Duration", content);
            VStack(durBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(durBlock.transform, "care.invite.duration");
            var duration = Chips(durBlock.transform, "DurationChips", new[] { new[] { "care.duration.0", "care.duration.1" }, new[] { "care.duration.2", "care.duration.3" } }, selected: 1);

            var consent = Card(content, "Consent");
            LText(consent.transform, "Title", "care.invite.consent", TextStyle.H3, ColorToken.TextPrimary);
            var consentText = Text(consent.transform, "Text", "", TextStyle.Body, ColorToken.TextPrimary);
            LText(consent.transform, "Review", "care.consent.review", TextStyle.Caption, ColorToken.TextTertiary);
            var agree = Chips(consent.transform, "Agree", new[] { new[] { "care.agree" } }, selected: 0);
            Set(agree, "multiple", true);
            Set(agree, "selectedMask", 0);
            agree.Refresh();
            var (errorRow, errorText) = ErrorRow(content);

            var sheet = p.root.AddComponent<GlucoCare.App.CareTeam.CareInviteSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "close", p.close);
            Set(sheet, "method", method.GetComponent<SegmentedControl>());
            Set(sheet, "value", value);
            Set(sheet, "valueLabel", valueLabel);
            Set(sheet, "scopes", scopes);
            Set(sheet, "duration", duration);
            Set(sheet, "consentText", consentText);
            Set(sheet, "agree", agree);
            Set(sheet, "errorRow", errorRow);
            Set(sheet, "errorText", errorText);
            Set(sheet, "save", p.save);
            Set(sheet, "cancel", p.cancel);
            Set(sheet, "scroll", p.scroll);
            return sheet;
        }

        // ================= Profile tab =================

        static ProfileScreenController BuildProfileScreen(Transform parent, ComponentPrefabBuilder.Library lib)
        {
            var screen = Create("Screen_Profile", parent);
            Stretch(screen);
            var content = ScrollView(screen.transform);
            var c = screen.AddComponent<ProfileScreenController>();

            LText(content, "Title", "profile.title", TextStyle.H1, ColorToken.TextPrimary);
            var name = Field(lib, content, "Name", "profile.name", "profile.name.placeholder", "profile.name.note", characterLimit: 40);
            Set(c, "nameInput", name);

            // Display
            SectionTitle(content, "Display", "home.display.title", Category.Neutral, IconId.Person);
            var display = Group(content, "Group_Display");
            var themeRow = Create("ThemeRow", display);
            VStack(themeRow, 0, Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)));
            Instantiate(lib.themeToggle, themeRow.transform, "ThemeToggle");
            var motionRow = Create("MotionRow", display);
            VStack(motionRow, 0, Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)));
            var motion = Instantiate(lib.themeToggle, motionRow.transform, "ReduceMotionToggle");
            SetLabelKey(motion, "settings.reduce_motion");
            Set(motion.GetComponent<ThemeToggle>(), "binding", (int)ThemeToggle.SwitchBinding.ReduceMotion);
            TopDivider(motionRow.transform);
            Set(c, "unitControl", SettingRow(display, lib, "UnitRow", "home.display.units", "unit.mg_dl", "unit.mmol_l"));
            Set(c, "languageControl", SettingRow(display, lib, "LanguageRow", "home.display.language", "language.en", "language.ar"));

            // Target range (read-only)
            SectionTitle(content, "Target", "profile.target.title", Category.Glucose, IconId.Droplet);
            var target = Card(content, "Card_Target");
            Set(c, "targetValue", Text(target.transform, "Value", "", TextStyle.H3, ColorToken.TextPrimary));
            LText(target.transform, "Note", "profile.target.note", TextStyle.Caption, ColorToken.TextSecondary);

            // Account (local-only)
            SectionTitle(content, "Account", "account.title", Category.Neutral, IconId.Person);
            var account = Card(content, "Card_Account");
            Set(c, "accountStatus", Text(account.transform, "Status", "", TextStyle.Body, ColorToken.TextPrimary));
            var accountButton = Instantiate(lib.buttonSecondary, account.transform, "Open");
            SetLabelKey(accountButton, "account.open");
            Set(c, "accountButton", accountButton.GetComponent<Button>());

            // Care team (sharing with a clinician; local until the online service exists)
            SectionTitle(content, "CareTeam", "care.title", Category.Neutral, IconId.Person);
            var care = Card(content, "Card_CareTeam");
            Set(c, "careSummary", Text(care.transform, "Summary", "", TextStyle.Body, ColorToken.TextPrimary));
            var openCare = Instantiate(lib.buttonSecondary, care.transform, "Open");
            SetLabelKey(openCare, "care.open");
            Set(c, "openCareTeam", openCare.GetComponent<Button>());

            // Weekly summary (engagement) + optional personal goal
            SectionTitle(content, "Engagement", "engage.title", Category.Neutral, IconId.Calendar);
            var engageGroup = Group(content, "Group_Engagement");
            Set(c, "weeklySummary", SettingRow(engageGroup, lib, "WeeklyRow", "engage.settings", "common.off", "common.on"));
            var goalRow = Create("GoalRow", engageGroup);
            VStack(goalRow, 0, Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.SM)));
            var goal = Field(lib, goalRow.transform, "ReadingsGoal", "engage.goal.readings", "engage.goal.placeholder", "engage.goal.help", characterLimit: 2);
            goal.contentType = TMP_InputField.ContentType.IntegerNumber;
            Set(c, "readingsGoal", goal);

            // Disclaimer
            SectionTitle(content, "Disclaimer", "profile.disclaimer", Category.Neutral, IconId.Alert);
            var disc = Card(content, "Card_Disclaimer");
            Set(c, "disclaimerStatus", Text(disc.transform, "Status", "", TextStyle.Body, ColorToken.TextSecondary));
            var discButton = Instantiate(lib.buttonText, disc.transform, "View");
            SetLabelKey(discButton, "profile.disclaimer.view");
            Set(c, "disclaimerButton", discButton.GetComponent<Button>());

            // Reminders (local notifications)
            SectionTitle(content, "Reminders", "notify.title", Category.Neutral, IconId.Bell);
            var remind = Group(content, "Group_Reminders");
            Set(c, "medicationReminders", SettingRow(remind, lib, "MedicationRow", "notify.medication", "common.off", "common.on"));
            Set(c, "glucoseReminders", SettingRow(remind, lib, "GlucoseRow", "notify.glucose", "common.off", "common.on"));
            var timesBlock = Create("GlucoseTimes", remind);
            VStack(timesBlock, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.SM)));
            Label(timesBlock.transform, "notify.glucose.times");
            var times = Chips(timesBlock.transform, "TimeChips", new[] { new[] { "07:00", "13:00" }, new[] { "18:30", "22:00" } }, selected: 0, localized: false);
            Set(times, "multiple", true);
            Set(times, "selectedMask", 0);
            times.Refresh();
            Set(c, "glucoseTimesBlock", timesBlock);
            Set(c, "glucoseTimes", times);
            var remindCard = Card(content, "Card_ReminderStatus");
            Set(c, "notifyStatus", Text(remindCard.transform, "Status", "", TextStyle.Body, ColorToken.TextPrimary));
            Set(c, "nextReminder", Text(remindCard.transform, "Next", "", TextStyle.Caption, ColorToken.TextSecondary));
            LText(remindCard.transform, "Privacy", "notify.privacy", TextStyle.Caption, ColorToken.TextTertiary);
            var allow = Instantiate(lib.buttonSecondary, remindCard.transform, "Allow");
            SetLabelKey(allow, "notify.ask.allow");
            Set(c, "allowNotifications", allow.GetComponent<Button>());

            // Reports
            SectionTitle(content, "Reports", "report.title", Category.Neutral, IconId.Chart);
            var reports = Instantiate(lib.buttonSecondary, content, "OpenReports");
            SetLabelKey(reports, "report.open");
            Set(c, "openReports", reports.GetComponent<Button>());

            // Data on this device: sample data / clear all (each confirmed)
            SectionTitle(content, "Data", "data.title", Category.Neutral, IconId.Home);
            var data = Card(content, "Card_Data");
            Set(c, "dataStatus", Text(data.transform, "Status", "", TextStyle.Body, ColorToken.TextPrimary));
            var loadDemo = Instantiate(lib.buttonSecondary, data.transform, "LoadSample");
            SetLabelKey(loadDemo, "data.demo.load");
            Set(c, "loadSampleData", loadDemo.GetComponent<Button>());
            var clear = Instantiate(lib.buttonText, data.transform, "ClearAll");
            SetLabelKey(clear, "data.clear");
            Set(clear.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);
            Set(c, "clearAllData", clear.GetComponent<Button>());

            // About
            SectionTitle(content, "About", "profile.about", Category.Neutral, IconId.List);
            var about = Card(content, "Card_About");
            Set(c, "version", Text(about.transform, "Version", "", TextStyle.Body, ColorToken.TextPrimary));
            LText(about.transform, "Data", "profile.about.data", TextStyle.Caption, ColorToken.TextSecondary);
            LText(about.transform, "Disclaimer", "home.disclaimer", TextStyle.Caption, ColorToken.TextTertiary);
            var replay = Instantiate(lib.buttonText, about.transform, "Replay");
            SetLabelKey(replay, "profile.welcome.replay");
            Set(c, "replayWelcome", replay.GetComponent<Button>());

            AddReveal(screen, content);
            return c;
        }

        /// <summary>Label above a full-width two-option switch (long labels never break mid-word).</summary>
        static SegmentedControl SettingRow(Transform group, ComponentPrefabBuilder.Library lib, string name, string labelKey, string option0, string option1)
        {
            var row = Create(name, group);
            VStack(row, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
            LText(row.transform, "Label", labelKey, TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            var control = Instantiate(lib.segmentedControl, row.transform, "Control");
            SetLabelKey(control.transform.Find("Segment_0").gameObject, option0);
            SetLabelKey(control.transform.Find("Segment_1").gameObject, option1);
            control.GetComponent<LayoutElement>().flexibleWidth = 1;
            TopDivider(row.transform);
            return control.GetComponent<SegmentedControl>();
        }
    }
}
