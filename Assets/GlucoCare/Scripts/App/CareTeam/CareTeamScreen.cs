using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GlucoCare.App.Common;
using GlucoCare.App.Persistence;
using GlucoCare.Core.Localization;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.CareTeam
{
    /// <summary>Care team: current shares (with revoke), invite a clinician, and the consent history.</summary>
    public sealed class CareTeamScreen : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [SerializeField] Button invite;
        [SerializeField] RectTransform list;
        [SerializeField] CareShareRowView rowPrefab;
        [SerializeField] GameObject empty;
        [SerializeField] TMP_Text history;

        ConfirmDialog confirm;
        Snackbar snackbar;
        CareInviteSheet inviteSheet;
        int decorations = -1;
        readonly List<CareShareRowView> rows = new List<CareShareRowView>();

        public bool IsOpen => sheet.IsOpen;
        public Button InviteButton => invite;
        public IReadOnlyList<CareShareRowView> Rows => rows;
        public string HistoryText => history.text;
        public int VisibleRows { get; private set; }

        public void Initialize(ConfirmDialog dialog, Snackbar bar, CareInviteSheet invites)
        {
            confirm = dialog;
            snackbar = bar;
            inviteSheet = invites;
            close.onClick.AddListener(sheet.Hide);
            invite.onClick.AddListener(inviteSheet.Open);
            AppState.Changed += () => { if (sheet.IsOpen) Render(); };
            Strings.LanguageChanged += () => { if (sheet.IsOpen) Render(); };
        }

        public void Open()
        {
            Render();
            sheet.Show();
        }

        public void Render()
        {
            if (decorations < 0) decorations = list.childCount;
            var now = DateTime.UtcNow;
            var shares = CareTeamStore.Shares.OrderByDescending(s => s.createdUtcTicks).ToList();
            for (int i = 0; i < shares.Count; i++)
            {
                while (rows.Count <= i)
                {
                    var row = Instantiate(rowPrefab, list, false);
                    row.RevokeRequested += AskRevoke;
                    rows.Add(row);
                }
                rows[i].gameObject.SetActive(true);
                rows[i].transform.SetSiblingIndex(decorations + i);
                rows[i].Bind(shares[i], now, showDivider: i < shares.Count - 1);
            }
            for (int i = shares.Count; i < rows.Count; i++) rows[i].gameObject.SetActive(false);
            VisibleRows = shares.Count;
            list.gameObject.SetActive(shares.Count > 0);
            empty.SetActive(shares.Count == 0);

            var sb = new StringBuilder();
            foreach (var ev in CareTeamStore.History.OrderByDescending(e => e.atUtcTicks))
            {
                var share = CareTeamStore.Shares.FirstOrDefault(s => s.id == ev.shareId);
                string who = share != null ? share.inviteValue : "—";
                string when = AppFormat.DayTime(new DateTime(ev.atUtcTicks, DateTimeKind.Utc).ToLocalTime(), DateTime.Now);
                string scopes = string.Join(Strings.Get("list.separator"), (ev.scopes ?? Array.Empty<string>()).Select(CareTeamStore.ScopeName));
                sb.AppendLine(Strings.Format(ev.action == "revoked" ? "care.history.revoked" : "care.history.granted", when, who, scopes, ev.consentVersion));
            }
            history.text = sb.Length > 0 ? sb.ToString().TrimEnd() : Strings.Get("care.history.none");
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }

        void AskRevoke(string id) =>
            confirm.Show(Strings.Get("care.revoke.title"), Strings.Get("care.revoke.body"), Strings.Get("care.revoke"), () =>
            {
                if (CareTeamStore.Revoke(id, DateTime.UtcNow)) snackbar.Show(Strings.Get("care.revoked"));
                Render();
            }, Strings.Get("common.cancel"), null);
    }
}
