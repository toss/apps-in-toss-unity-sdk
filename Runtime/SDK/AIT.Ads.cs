// -----------------------------------------------------------------------
// <copyright file="AIT.Ads.cs" company="Toss">
//     Copyright (c) Toss. All rights reserved.
//     Apps in Toss Unity SDK - Ads APIs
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
    /// Apps in Toss Platform API - Ads
    /// </summary>
    public static partial class AIT
    {
        /// <summary>
        /// 전체 화면 광고(전면 광고·리워드 광고)를 미리 불러와요. Toss Ad나 Google AdMob 광고 중 하나를 불러와요.
        /// `isSupported()`로 지원 여부를 확인할 수 있어요.
        /// </summary>
        /// <param name="onEvent">이벤트 콜백</param>
        /// <param name="onError">에러 콜백</param>
        /// <returns>구독 취소를 위한 Action</returns>
        [Preserve]
        [APICategory("Ads")]
        public static Action AdsLoadFullScreenAd(
            Action<LoadFullScreenAdEvent> onEvent,
            LoadFullScreenAdOptions options = null,
            Action<AITException> onError = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = AITCore.Instance.RegisterSubscriptionCallback<LoadFullScreenAdEvent>(
                onEvent,
                onError
            );
            __AdsLoadFullScreenAd_Internal(AITJsonSettings.Serialize(options), subscriptionId, "LoadFullScreenAdEvent");
            return () => AITCore.Instance.Unsubscribe(subscriptionId);
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsLoadFullScreenAd called");
            return () => UnityEngine.Debug.Log($"[AIT Mock] AdsLoadFullScreenAd cancelled");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsLoadFullScreenAd_Internal(string options, string subscriptionId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.loadFullScreenAd`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsLoadFullScreenAdIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsLoadFullScreenAdIsSupported"
            );
            __AdsLoadFullScreenAdIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsLoadFullScreenAdIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsLoadFullScreenAdIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsLoadFullScreenAdIsSupported"
            );
            __AdsLoadFullScreenAdIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsLoadFullScreenAdIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsLoadFullScreenAdIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// `Ads.loadFullScreenAd`로 미리 불러온 전체 화면 광고를 표시해요.
        /// `isSupported()`로 지원 여부를 확인할 수 있어요.
        /// </summary>
        /// <param name="onEvent">이벤트 콜백</param>
        /// <param name="onError">에러 콜백</param>
        /// <returns>구독 취소를 위한 Action</returns>
        [Preserve]
        [APICategory("Ads")]
        public static Action AdsShowFullScreenAd(
            Action<ShowFullScreenAdEvent> onEvent,
            ShowFullScreenAdOptions options = null,
            Action<AITException> onError = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = AITCore.Instance.RegisterSubscriptionCallback<ShowFullScreenAdEvent>(
                onEvent,
                onError
            );
            __AdsShowFullScreenAd_Internal(AITJsonSettings.Serialize(options), subscriptionId, "ShowFullScreenAdEvent");
            return () => AITCore.Instance.Unsubscribe(subscriptionId);
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsShowFullScreenAd called");
            return () => UnityEngine.Debug.Log($"[AIT Mock] AdsShowFullScreenAd cancelled");
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsShowFullScreenAd_Internal(string options, string subscriptionId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.showFullScreenAd`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsShowFullScreenAdIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsShowFullScreenAdIsSupported"
            );
            __AdsShowFullScreenAdIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsShowFullScreenAdIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsShowFullScreenAdIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsShowFullScreenAdIsSupported"
            );
            __AdsShowFullScreenAdIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsShowFullScreenAdIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsShowFullScreenAdIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 배너 광고 SDK를 초기화해요. 배너를 붙이기 전에 한 번 호출해야 해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable AdsInitializeBanner(InitializeBannerOptions options, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = __AdsInitializeBanner_Subscribe(options);
            var acs = new AwaitableCompletionSource();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => acs.SetResult(),
                error =>
                {
                    AITCore.Instance.Unsubscribe(subscriptionId);
                    acs.SetException(error);
                },
                timeoutMs,
                "AdsInitializeBanner"
            );
            __AdsInitializeBanner_Internal(AITJsonSettings.Serialize(options), subscriptionId, callbackId, "void");
            await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsInitializeBanner called");
            await Awaitable.NextFrameAsync();
            // void return - nothing to return
#endif
        }
#else
        public static async Task AdsInitializeBanner(InitializeBannerOptions options, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = __AdsInitializeBanner_Subscribe(options);
            var tcs = new TaskCompletionSource<object>();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => tcs.TrySetResult(null),
                error =>
                {
                    AITCore.Instance.Unsubscribe(subscriptionId);
                    tcs.TrySetException(error);
                },
                timeoutMs,
                "AdsInitializeBanner"
            );
            __AdsInitializeBanner_Internal(AITJsonSettings.Serialize(options), subscriptionId, callbackId, "void");
            await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsInitializeBanner called");
            await Task.CompletedTask;
            // void return - nothing to return
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>options.Callbacks의 콜백을 JS 이벤트(AITCallbackBagEvent)에 연결하고 구독 ID를 돌려준다.</summary>
        private static string __AdsInitializeBanner_Subscribe(InitializeBannerOptions options)
        {
            var bagCallbacks = options?.Callbacks;
            return AITCore.Instance.RegisterSubscriptionCallback<AITCallbackBagEvent>(
                evt =>
                {
                    if (bagCallbacks == null || evt == null) return;
                    switch (evt.Event)
                    {
                        case "onInitialized":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnInitialized);
                            break;
                        case "onInitializationFailed":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnInitializationFailed, evt.Payload);
                            break;
                    }
                },
                null
            );
        }

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsInitializeBanner_Internal(string options, string subscriptionId, string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.initializeBanner`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsInitializeBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsInitializeBannerIsSupported"
            );
            __AdsInitializeBannerIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsInitializeBannerIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsInitializeBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsInitializeBannerIsSupported"
            );
            __AdsInitializeBannerIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsInitializeBannerIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsInitializeBannerIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 스타일 프리셋을 적용한 배너 광고를 DOM 요소에 붙여요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <returns>Destroy를 부르면 붙여 둔 JS 쪽 자원과 콜백 구독을 함께 해제한다.</returns>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<AttachBannerResult> AdsAttachBanner(string adGroupId, string target, AdsAttachBannerOptions options = null, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = __AdsAttachBanner_Subscribe(options);
            var acs = new AwaitableCompletionSource<AttachBannerResult>();
            string callbackId = AITCore.Instance.RegisterCallback<AttachBannerResult>(
                result =>
                {
                    var handle = result ?? new AttachBannerResult();
                    handle.Destroy = () => AITCore.Instance.Unsubscribe(subscriptionId);
                    acs.SetResult(handle);
                },
                error =>
                {
                    AITCore.Instance.Unsubscribe(subscriptionId);
                    acs.SetException(error);
                },
                timeoutMs,
                "AdsAttachBanner"
            );
            __AdsAttachBanner_Internal(adGroupId, target, AITJsonSettings.Serialize(options), subscriptionId, callbackId, "AttachBannerResult");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBanner called");
            await Awaitable.NextFrameAsync();
            return new AttachBannerResult { Destroy = () => UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBanner destroyed") };
#endif
        }
#else
        public static async Task<AttachBannerResult> AdsAttachBanner(string adGroupId, string target, AdsAttachBannerOptions options = null, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string subscriptionId = __AdsAttachBanner_Subscribe(options);
            var tcs = new TaskCompletionSource<AttachBannerResult>();
            string callbackId = AITCore.Instance.RegisterCallback<AttachBannerResult>(
                result =>
                {
                    var handle = result ?? new AttachBannerResult();
                    handle.Destroy = () => AITCore.Instance.Unsubscribe(subscriptionId);
                    tcs.TrySetResult(handle);
                },
                error =>
                {
                    AITCore.Instance.Unsubscribe(subscriptionId);
                    tcs.TrySetException(error);
                },
                timeoutMs,
                "AdsAttachBanner"
            );
            __AdsAttachBanner_Internal(adGroupId, target, AITJsonSettings.Serialize(options), subscriptionId, callbackId, "AttachBannerResult");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBanner called");
            await Task.CompletedTask;
            return new AttachBannerResult { Destroy = () => UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBanner destroyed") };
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>options.Callbacks의 콜백을 JS 이벤트(AITCallbackBagEvent)에 연결하고 구독 ID를 돌려준다.</summary>
        private static string __AdsAttachBanner_Subscribe(AdsAttachBannerOptions options)
        {
            var bagCallbacks = options?.Callbacks;
            return AITCore.Instance.RegisterSubscriptionCallback<AITCallbackBagEvent>(
                evt =>
                {
                    if (bagCallbacks == null || evt == null) return;
                    switch (evt.Event)
                    {
                        case "onAdRendered":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnAdRendered, evt.Payload);
                            break;
                        case "onAdViewable":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnAdViewable, evt.Payload);
                            break;
                        case "onAdClicked":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnAdClicked, evt.Payload);
                            break;
                        case "onAdImpression":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnAdImpression, evt.Payload);
                            break;
                        case "onAdFailedToRender":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnAdFailedToRender, evt.Payload);
                            break;
                        case "onNoFill":
                            AITCore.InvokeCallbackBag(bagCallbacks.OnNoFill, evt.Payload);
                            break;
                    }
                },
                null
            );
        }

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsAttachBanner_Internal(string adGroupId, string target, string options, string subscriptionId, string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.attachBanner`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsAttachBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsAttachBannerIsSupported"
            );
            __AdsAttachBannerIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBannerIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsAttachBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsAttachBannerIsSupported"
            );
            __AdsAttachBannerIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsAttachBannerIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsAttachBannerIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 슬롯 ID로 배너 하나를 제거해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable AdsDestroyBanner(string slotId, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => acs.SetResult(),
                error => acs.SetException(error),
                timeoutMs,
                "AdsDestroyBanner"
            );
            __AdsDestroyBanner_Internal(slotId, callbackId, "void");
            await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyBanner called");
            await Awaitable.NextFrameAsync();
            // void return - nothing to return
#endif
        }
#else
        public static async Task AdsDestroyBanner(string slotId, int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<object>();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => tcs.TrySetResult(null),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsDestroyBanner"
            );
            __AdsDestroyBanner_Internal(slotId, callbackId, "void");
            await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyBanner called");
            await Task.CompletedTask;
            // void return - nothing to return
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsDestroyBanner_Internal(string slotId, string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.destroyBanner`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsDestroyBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsDestroyBannerIsSupported"
            );
            __AdsDestroyBannerIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyBannerIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsDestroyBannerIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsDestroyBannerIsSupported"
            );
            __AdsDestroyBannerIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyBannerIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsDestroyBannerIsSupported_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 붙어 있는 모든 배너를 한 번에 제거해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable AdsDestroyAllBanners(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => acs.SetResult(),
                error => acs.SetException(error),
                timeoutMs,
                "AdsDestroyAllBanners"
            );
            __AdsDestroyAllBanners_Internal(callbackId, "void");
            await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyAllBanners called");
            await Awaitable.NextFrameAsync();
            // void return - nothing to return
#endif
        }
#else
        public static async Task AdsDestroyAllBanners(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<object>();
            string callbackId = AITCore.Instance.RegisterCallback<object>(
                result => tcs.TrySetResult(null),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsDestroyAllBanners"
            );
            __AdsDestroyAllBanners_Internal(callbackId, "void");
            await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyAllBanners called");
            await Task.CompletedTask;
            // void return - nothing to return
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsDestroyAllBanners_Internal(string callbackId, string typeName);
#endif
        /// <summary>
        /// 현재 앱 버전과 환경에서 `Ads.destroyAllBanners`를 사용할 수 있는지 확인해요.
        /// </summary>
        /// <param name="timeoutMs">Optional client-side timeout in milliseconds. 0 (the default) waits indefinitely; a positive value throws <see cref="AITClientTimeoutException"/> if no response arrives before the deadline. The underlying platform work is not cancelled.</param>
        /// <exception cref="AITException">Thrown when the API call fails</exception>
        /// <exception cref="AITClientTimeoutException">Thrown when the timeoutMs deadline elapses before a response arrives</exception>
        [Preserve]
        [APICategory("Ads")]
#if UNITY_6000_0_OR_NEWER
        public static async Awaitable<bool> AdsDestroyAllBannersIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var acs = new AwaitableCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => acs.SetResult(result),
                error => acs.SetException(error),
                timeoutMs,
                "AdsDestroyAllBannersIsSupported"
            );
            __AdsDestroyAllBannersIsSupported_Internal(callbackId, "bool");
            return await acs.Awaitable;
#else
            // Unity Editor mock implementation (Unity 6+)
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyAllBannersIsSupported called");
            await Awaitable.NextFrameAsync();
            return false;
#endif
        }
#else
        public static async Task<bool> AdsDestroyAllBannersIsSupported(int timeoutMs = 0)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var tcs = new TaskCompletionSource<bool>();
            string callbackId = AITCore.Instance.RegisterCallback<bool>(
                result => tcs.TrySetResult(result),
                error => tcs.TrySetException(error),
                timeoutMs,
                "AdsDestroyAllBannersIsSupported"
            );
            __AdsDestroyAllBannersIsSupported_Internal(callbackId, "bool");
            return await tcs.Task;
#else
            // Unity Editor mock implementation
            UnityEngine.Debug.Log($"[AIT Mock] AdsDestroyAllBannersIsSupported called");
            await Task.CompletedTask;
            return false;
#endif
        }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AdsDestroyAllBannersIsSupported_Internal(string callbackId, string typeName);
#endif
    }
}
