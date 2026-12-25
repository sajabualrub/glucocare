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
    public sealed class CareShareRowView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtitle;
        [SerializeField] TMP_Text statusLabel;
        [SerializeField] Button revoke;
        [SerializeField] GameObject divider;

        string id;
        public event Action<string> RevokeRequested;
        public Button RevokeButton => revoke;
        public string ShareId => id;

        void Awake() => revoke.onClick.AddListener(() => { if (id != null) RevokeRequested?.Invoke(id); });

        public void Bind(CareShareDto share, DateTime utcNow, bool showDivider)
        {
            id = share.id;
            title.text = string.IsNullOrEmpty(share.clinicianName) ? share.inviteValue : share.clinicianName;
            string scopes = string.Join(Strings.Get("list.separator"), (share.scopes ?? Array.Empty<string>()).Select(CareTeamStore.ScopeName));
            string until = share.expiresUtcTicks > 0
                ? Strings.Format("care.until", AppFormat.LongDate(new DateTime(share.expiresUtcTicks, DateTimeKind.Utc).ToLocalTime()))
                : Strings.Get("care.until_revoked");
            subtitle.text = scopes + "\n" + until;
            string status = CareTeamStore.EffectiveStatus(share, utcNow);
            statusLabel.text = Strings.Get("care.status." + status);
            revoke.gameObject.SetActive(status == "pending" || status == "active");
            if (divider != null) divider.SetActive(showDivider);
        }
    }
}
