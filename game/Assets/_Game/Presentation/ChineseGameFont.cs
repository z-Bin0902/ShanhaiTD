using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShanhaiTD.Presentation
{
    public static class ChineseGameFont
    {
        private static Font _shared;
        public static Font Shared
        {
            get
            {
                if (_shared != null) return _shared;
                // A distributable font may be supplied here later. Never copy proprietary OS fonts.
                _shared = Resources.Load<Font>("Fonts/GameChinese");
                if (_shared != null) return _shared;
                var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), StringComparer.OrdinalIgnoreCase);
                foreach (var family in new[] { "Microsoft YaHei", "Microsoft YaHei UI", "Noto Sans CJK SC",
                    "Noto Sans SC", "Noto Sans CJK", "Droid Sans Fallback", "PingFang SC", "SimHei" })
                {
                    if (!installed.Contains(family)) continue;
                    var candidate = Font.CreateDynamicFontFromOSFont(family, 32);
                    if (candidate != null && candidate.HasCharacter('山')) { _shared = candidate; return _shared; }
                    if (candidate != null) UnityEngine.Object.Destroy(candidate);
                }
                // Android OEMs do not always enumerate fallback families. Let the OS resolve it.
                _shared = Font.CreateDynamicFontFromOSFont("sans-serif", 32);
                if (_shared == null) _shared = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _shared;
            }
        }
    }
}
