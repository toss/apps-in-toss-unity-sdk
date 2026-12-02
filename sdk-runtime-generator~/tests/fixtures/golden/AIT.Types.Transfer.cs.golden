// -----------------------------------------------------------------------
// <copyright file="AIT.Types.Transfer.cs" company="Toss">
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
    public enum GetAppsInTossTransferResultResponseStatus
    {
        [EnumMember(Value = "SUCCESS")]
        SUCCESS,
        [EnumMember(Value = "EXPIRED")]
        EXPIRED,
        [EnumMember(Value = "RESERVED")]
        RESERVED,
        [EnumMember(Value = "PENDING")]
        PENDING,
        [EnumMember(Value = "FAILED")]
        FAILED
    }

    [Serializable]
    [Preserve]
    public partial class TransferRequestOptions
    {
        [Preserve]
        public double? Amount; // optional
        [Preserve]
        public double? DepositBankCode; // optional
        [Preserve]
        public string DepositAccountNo; // optional

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class StartAppsInTossTransferResponse
    {
        [Preserve]
        public bool Success;
        [Preserve]
        public string TransferId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class GetAppsInTossTransferResultParams
    {
        [Preserve]
        public string TransferId;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class GetAppsInTossTransferResultResponse
    {
        [Preserve]
        public string TransferId;
        [Preserve]
        public GetAppsInTossTransferResultResponseStatus Status;
        [Preserve]
        public double? Amount;
        [Preserve]
        public string CompletedAt;
        [Preserve]
        public string ExpiredAt;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }

    [Serializable]
    [Preserve]
    public partial class TransferBankCodesResult
    {
        [Preserve]
        public double TOSSBANK;
        [Preserve]
        public double KAKAOBANK;
        [Preserve]
        public double KBANK;
        [Preserve]
        public double KOOKMIN;
        [Preserve]
        public double SHINHAN;
        [Preserve]
        public double WOORI;
        [Preserve]
        public double HANA;
        [Preserve]
        public double IBK;
        [Preserve]
        public double KDBBANK;
        [Preserve]
        public double NONGHYEOP;
        [Preserve]
        public double LOCALNONGHYEOP;
        [Preserve]
        public double SC;
        [Preserve]
        public double CITI;
        [Preserve]
        public double IMBANK;
        [Preserve]
        public double BUSANBANK;
        [Preserve]
        public double KYONGNAMBANK;
        [Preserve]
        public double GWANGJUBANK;
        [Preserve]
        public double JEONBUKBANK;
        [Preserve]
        public double JEJUBANK;
        [Preserve]
        public double SUHYEOP;
        [Preserve]
        public double POST;
        [Preserve]
        public double SAEMAUL;
        [Preserve]
        public double SHINHYEOP;
        [Preserve]
        public double SAVINGBANK;
        [Preserve]
        public double SANLIM;
        [Preserve]
        public double TOSS_SECURITIES;
        [Preserve]
        public double MIRAE_ASSET_SECURITIES;
        [Preserve]
        public double SAMSUNG_SECURITIES;
        [Preserve]
        public double KOREA_INVESTMENT_AND_SECURITIES;
        [Preserve]
        public double NH_INVESTMENT_AND_SECURITIES;
        [Preserve]
        public double KIWOOM_SECURITIES;
        [Preserve]
        public double KB_SECURITIES;
        [Preserve]
        public double SHINHAN_SECURITIES;
        [Preserve]
        public double HANA_SECURITIES;
        [Preserve]
        public double DAISHIN_SECURITIES;
        [Preserve]
        public double MERITZ_SECURITIES;
        [Preserve]
        public double KYOBO_SECURITIES;
        [Preserve]
        public double HANWHA_INVESTMENT_AND_SECURITIES;
        [Preserve]
        public double SK_SECURITIES;
        [Preserve]
        public double YUANTA_SECURITIES;
        [Preserve]
        public double EUGENE_INVESTMENT_AND_SECURITIES;
        [Preserve]
        public double DB_SECURITIES;
        [Preserve]
        public double SHINYOUNG_SECURITIES;
        [Preserve]
        public double KAKAOPAY_SECURITIES;

        [Preserve]
        public System.Collections.Generic.IDictionary<string, JsonValue> _extensionData;
    }
}
