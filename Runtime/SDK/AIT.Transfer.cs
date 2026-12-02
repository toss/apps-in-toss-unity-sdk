// -----------------------------------------------------------------------
// <copyright file="AIT.Transfer.cs" company="Toss">
//     Copyright (c) Toss. All rights reserved.
//     Apps in Toss Unity SDK - Transfer APIs
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.Scripting;
#if UNITY_6000_0_OR_NEWER
using UnityEngine;
#endif

namespace AppsInToss
{
    /// <summary>
    /// Apps in Toss Platform API - Transfer
    /// </summary>
    public static partial class AIT
    {
        /// <summary>
        /// 토스 송금 화면을 열어요. 금액과 입금처를 생략하면 사용자가 송금 화면에서 직접 입력해요.
        /// 응답의 `success`는 사용자가 송금 화면을 끝까지 진행했는지 여부이고 최종 송금 상태는 `Transfer.getResult`로 확인해요.
        /// 실패하면 `SERVICE_UNAVAILABLE`·`FEATURE_NOT_APPROVED`·`INVALID_PARAMS`·`ISSUE_REJECTED` 코드를, 알 수 없는 오류면 `UNKNOWN_ERROR`를 담은 에러를 던져요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Transfer")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<StartAppsInTossTransferResponse> TransferRequest(TransferRequestOptions options = null, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<StartAppsInTossTransferResponse>();
            string callbackId = AITCore.Instance.RegisterCallback<StartAppsInTossTransferResponse>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "TransferRequest"
            );
            __TransferRequest_Internal(AITJsonSettings.Serialize(options), callbackId, "StartAppsInTossTransferResponse");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] TransferRequest called");
            await Awaitable.NextFrameAsync();
            return default(StartAppsInTossTransferResponse);
#endif
        }
#else
        public static async Task<StartAppsInTossTransferResponse> TransferRequest(TransferRequestOptions options = null, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<StartAppsInTossTransferResponse>();
            string callbackId = AITCore.Instance.RegisterCallback<StartAppsInTossTransferResponse>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "TransferRequest"
            );
            __TransferRequest_Internal(AITJsonSettings.Serialize(options), callbackId, "StartAppsInTossTransferResponse");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] TransferRequest called");
            await Task.CompletedTask;
            return default(StartAppsInTossTransferResponse);
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __TransferRequest_Internal(string options, string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Transfer.request`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Transfer")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> TransferRequestIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "TransferRequestIsSupported"
            );
            __TransferRequestIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] TransferRequestIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> TransferRequestIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "TransferRequestIsSupported"
            );
            __TransferRequestIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] TransferRequestIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __TransferRequestIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 송금 결과를 조회해요. 지연이체(`PENDING`) 추적과 화면 재진입 복구에 써요.
        /// 거래를 찾을 수 없으면 `TRANSFER_NOT_FOUND` 코드를 담은 에러를 던져요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Transfer")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<GetAppsInTossTransferResultResponse> TransferGetResult(GetAppsInTossTransferResultParams options, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<GetAppsInTossTransferResultResponse>();
            string callbackId = AITCore.Instance.RegisterCallback<GetAppsInTossTransferResultResponse>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "TransferGetResult"
            );
            __TransferGetResult_Internal(AITJsonSettings.Serialize(options), callbackId, "GetAppsInTossTransferResultResponse");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] TransferGetResult called");
            await Awaitable.NextFrameAsync();
            return default(GetAppsInTossTransferResultResponse);
#endif
        }
#else
        public static async Task<GetAppsInTossTransferResultResponse> TransferGetResult(GetAppsInTossTransferResultParams options, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<GetAppsInTossTransferResultResponse>();
            string callbackId = AITCore.Instance.RegisterCallback<GetAppsInTossTransferResultResponse>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "TransferGetResult"
            );
            __TransferGetResult_Internal(AITJsonSettings.Serialize(options), callbackId, "GetAppsInTossTransferResultResponse");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] TransferGetResult called");
            await Task.CompletedTask;
            return default(GetAppsInTossTransferResultResponse);
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __TransferGetResult_Internal(string options, string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Transfer.getResult`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Transfer")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> TransferGetResultIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "TransferGetResultIsSupported"
            );
            __TransferGetResultIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] TransferGetResultIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> TransferGetResultIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "TransferGetResultIsSupported"
            );
            __TransferGetResultIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] TransferGetResultIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __TransferGetResultIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 송금 입금처 기관 코드(금융결제원 기관코드)예요. `Transfer.request`의 `depositBankCode`에 넣어요.
        /// 유효성은 송금 시점에 최종 판정돼요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Transfer")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<TransferBankCodesResult> TransferBankCodes(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<TransferBankCodesResult>();
            string callbackId = AITCore.Instance.RegisterCallback<TransferBankCodesResult>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "TransferBankCodes"
            );
            __TransferBankCodes_Internal(callbackId, "TransferBankCodesResult");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] TransferBankCodes called");
            await Awaitable.NextFrameAsync();
            return default(TransferBankCodesResult);
#endif
        }
#else
        public static async Task<TransferBankCodesResult> TransferBankCodes(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<TransferBankCodesResult>();
            string callbackId = AITCore.Instance.RegisterCallback<TransferBankCodesResult>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "TransferBankCodes"
            );
            __TransferBankCodes_Internal(callbackId, "TransferBankCodesResult");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] TransferBankCodes called");
            await Task.CompletedTask;
            return default(TransferBankCodesResult);
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __TransferBankCodes_Internal(string callbackId, string typeName);
#endif
    }
}
