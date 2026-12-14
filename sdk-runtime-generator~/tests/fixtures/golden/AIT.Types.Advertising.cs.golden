// -----------------------------------------------------------------------
// <copyright file="AIT.Types.Advertising.cs" company="Toss">
//     Copyright (c) Toss. All rights reserved.
//     Apps in Toss Unity SDK - Type Definitions
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using UnityEngine;
using UnityEngine.Scripting;

namespace AppsInToss
{
    [Serializable]
    [Preserve]
    public partial class GoogleAdMobLoadAppsInTossAdMobArgs
    {
        [Preserve]
        public LoadAdMobOptions Options; // optional
        public System.Action<LoadAdMobEvent> OnEvent;
        public System.Action<Error> OnError;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class LoadAdMobOptions
    {
        [Preserve]
        public string AdGroupId;
        [Preserve]
        public string Referrer; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class GoogleAdMobShowAppsInTossAdMobArgs
    {
        [Preserve]
        public ShowAdMobOptions Options; // optional
        public System.Action<ShowAdMobEvent> OnEvent;
        public System.Action<Error> OnError;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class ShowAdMobOptions
    {
        [Preserve]
        public string AdGroupId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class IsAdMobLoadedOptions
    {
        [Preserve]
        public string AdGroupId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class TossAdsAttachOptions
    {
        [Preserve]
        [Obsolete("Use ThemeTyped")]
        public string Theme; // optional

        /// <summary>
        /// <see cref="Theme"/>를 <see cref="NavigationBarTheme"/>로 읽고 쓴다. 정의에 없는 문자열이면 읽을 때 null이고,
        /// 그 문자열은 <see cref="Theme"/>에 그대로 남는다. 값을 쓰면 <see cref="Theme"/>도 함께 바뀐다.
        /// </summary>
        public NavigationBarTheme? ThemeTyped
        {
            get => AITCompat.ParseEnum<NavigationBarTheme>(Theme);
            set => Theme = AITCompat.ToWire(value);
        }
        [Preserve]
        public string Padding; // optional
        [Preserve]
        public BannerSlotCallbacks Callbacks; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class TossAdsAttachBannerOptions
    {
        [Preserve]
        [Obsolete("Use ThemeTyped")]
        public string Theme; // optional

        /// <summary>
        /// <see cref="Theme"/>를 <see cref="AdsAttachBannerOptionsTheme"/>로 읽고 쓴다. 정의에 없는 문자열이면 읽을 때 null이고,
        /// 그 문자열은 <see cref="Theme"/>에 그대로 남는다. 값을 쓰면 <see cref="Theme"/>도 함께 바뀐다.
        /// </summary>
        public AdsAttachBannerOptionsTheme? ThemeTyped
        {
            get => AITCompat.ParseEnum<AdsAttachBannerOptionsTheme>(Theme);
            set => Theme = AITCompat.ToWire(value);
        }
        [Preserve]
        [Obsolete("Use ToneTyped")]
        public string Tone; // optional

        /// <summary>
        /// <see cref="Tone"/>를 <see cref="AdsAttachBannerOptionsTone"/>로 읽고 쓴다. 정의에 없는 문자열이면 읽을 때 null이고,
        /// 그 문자열은 <see cref="Tone"/>에 그대로 남는다. 값을 쓰면 <see cref="Tone"/>도 함께 바뀐다.
        /// </summary>
        public AdsAttachBannerOptionsTone? ToneTyped
        {
            get => AITCompat.ParseEnum<AdsAttachBannerOptionsTone>(Tone);
            set => Tone = AITCompat.ToWire(value);
        }
        [Preserve]
        [Obsolete("Use VariantTyped")]
        public string Variant; // optional

        /// <summary>
        /// <see cref="Variant"/>를 <see cref="AdsAttachBannerOptionsVariant"/>로 읽고 쓴다. 정의에 없는 문자열이면 읽을 때 null이고,
        /// 그 문자열은 <see cref="Variant"/>에 그대로 남는다. 값을 쓰면 <see cref="Variant"/>도 함께 바뀐다.
        /// </summary>
        public AdsAttachBannerOptionsVariant? VariantTyped
        {
            get => AITCompat.ParseEnum<AdsAttachBannerOptionsVariant>(Variant);
            set => Variant = AITCompat.ToWire(value);
        }
        [Preserve]
        public BannerSlotCallbacks Callbacks; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class ShowFullScreenAdEvent
    {
        /// <summary>Event type: clicked, dismissed, failedToShow, impression, show, userEarnedReward, requested</summary>
        [Preserve]
        public string Type;
        /// <summary>Event data (only for userEarnedReward)</summary>
        [Preserve]
        public ShowFullScreenAdEventData Data; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class ShowFullScreenAdEventData
    {
        [Preserve]
        public string UnitType;
        [Preserve]
        public double UnitAmount;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class LoadFullScreenAdEvent
    {
        [Preserve]
        public string Type;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class LoadFullScreenAdOptions
    {
        [Preserve]
        public string AdGroupId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class ShowFullScreenAdOptions
    {
        [Preserve]
        public string AdGroupId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }
}
