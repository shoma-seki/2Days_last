using System;
using System.Collections.Generic;
using UnityEngine;

namespace HammerGame.Stage
{
    [Serializable]
    public sealed class DeathReasonTextSettings
    {
        [Serializable]
        private sealed class Entry
        {
            [SerializeField, Tooltip("DamageInfo.Kind に設定される死亡原因の識別子です。")]
            private string damageKind = string.Empty;
            [SerializeField, TextArea, Tooltip("この死亡原因で画面に表示する文章です。")]
            private string message = string.Empty;

            public Entry(string damageKind, string message)
            {
                this.damageKind = damageKind;
                this.message = message;
            }

            public bool Matches(string kind) =>
                string.Equals(damageKind, kind, StringComparison.OrdinalIgnoreCase);

            public string Message => message;
        }

        [SerializeField, TextArea, Tooltip("登録されていない死亡原因で表示する文章です。")]
        private string fallbackMessage = "死亡理由：原因不明";

        [SerializeField, Tooltip("死亡原因の識別子と表示文章の対応表です。文章はここで簡単に変更できます。")]
        private List<Entry> messages = new List<Entry>
        {
            new Entry("enemy-melee", "死亡理由：敵の近接攻撃"),
            new Entry("enemy-projectile", "死亡理由：敵の弾に命中")
        };

        public string Resolve(string damageKind)
        {
            if (messages != null)
            {
                for (var i = 0; i < messages.Count; i++)
                {
                    var entry = messages[i];
                    if (entry != null && entry.Matches(damageKind) && !string.IsNullOrWhiteSpace(entry.Message))
                    {
                        return entry.Message;
                    }
                }
            }

            return fallbackMessage ?? string.Empty;
        }
    }
}
