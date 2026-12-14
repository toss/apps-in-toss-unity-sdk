// -----------------------------------------------------------------------
// <copyright file="AIT.Types.Ads.cs" company="Toss">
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
    public enum AdsAttachBannerOptionsTheme
    {
        [EnumMember(Value = "light")]
        Light,
        [EnumMember(Value = "dark")]
        Dark,
        [EnumMember(Value = "auto")]
        Auto
    }

    public enum AdsAttachBannerOptionsTone
    {
        [EnumMember(Value = "blackAndWhite")]
        BlackAndWhite,
        [EnumMember(Value = "grey")]
        Grey
    }

    public enum AdsAttachBannerOptionsVariant
    {
        [EnumMember(Value = "card")]
        Card,
        [EnumMember(Value = "expanded")]
        Expanded
    }

    [Serializable]
    [Preserve]
    public partial class Error
    {
        [Preserve]
        public string Name;
        [Preserve]
        public string Message;
        [Preserve]
        public string Stack; // optional
        [Preserve]
        public object Cause; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class AdsAttachBannerOptions
    {
        [Preserve]
        public AdsAttachBannerOptionsTheme? Theme; // optional
        [Preserve]
        public AdsAttachBannerOptionsTone? Tone; // optional
        [Preserve]
        public AdsAttachBannerOptionsVariant? Variant; // optional
        [Preserve]
        public BannerSlotCallbacks Callbacks; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class BannerSlotCallbacks
    {
        public System.Action<BannerSlotEventPayload> OnAdRendered; // optional
        public System.Action<BannerSlotEventPayload> OnAdViewable; // optional
        public System.Action<BannerSlotEventPayload> OnAdClicked; // optional
        public System.Action<BannerSlotEventPayload> OnAdImpression; // optional
        public System.Action<BannerSlotErrorPayload> OnAdFailedToRender; // optional
        public System.Action<BannerSlotCallbacksOnNoFillParam> OnNoFill; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class BannerSlotCallbacksOnNoFillParam
    {
        [Preserve]
        public string SlotId;
        [Preserve]
        public string AdGroupId;
        [Preserve]
        public Dictionary<string, object> AdMetadata;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }
}
