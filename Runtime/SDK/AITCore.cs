// -----------------------------------------------------------------------
// <copyright file="AITCore.cs" company="Toss">
//     Copyright (c) Toss. All rights reserved.
//     Generated from @apps-in-toss/web-framework
// </copyright>
// -----------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("AppsInToss.Helpers")]

namespace AppsInToss
{
    /// <summary>
    /// 하위 호환 멤버(`[Obsolete]` 필드의 `Typed` 쌍, 옛 반환 타입 래퍼)가 쓰는 변환 도우미.
    /// </summary>
    internal static class AITCompat
    {
        private static class EnumWireMap<T> where T : struct, Enum
        {
            internal static readonly Dictionary<string, T> FromWire = new Dictionary<string, T>();
            internal static readonly Dictionary<T, string> ToWireValue = new Dictionary<T, string>();

            static EnumWireMap()
            {
                foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    var member = field.GetCustomAttribute<EnumMemberAttribute>();
                    string wire = member != null && member.Value != null ? member.Value : field.Name;
                    var value = (T)field.GetValue(null);
                    FromWire[wire] = value;
                    ToWireValue[value] = wire;
                }
            }
        }

        /// <summary>와이어 문자열을 enum으로 바꾼다. 정의에 없는 값이거나 null이면 null.</summary>
        internal static T? ParseEnum<T>(string wire) where T : struct, Enum
        {
            if (wire == null) return null;
            return EnumWireMap<T>.FromWire.TryGetValue(wire, out var value) ? value : (T?)null;
        }

        /// <summary>enum을 와이어 문자열(EnumMember 값)로 바꾼다. null이면 null.</summary>
        internal static string ToWire<T>(T? value) where T : struct, Enum
        {
            if (!value.HasValue) return null;
            return EnumWireMap<T>.ToWireValue.TryGetValue(value.Value, out var wire) ? wire : null;
        }
    }

    /// <summary>
    /// Attribute to mark API methods with their category for grouping in UI.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public partial class APICategoryAttribute : Attribute
    {
        /// <summary>
        /// The category name (e.g., "Authentication", "Payment", "Location")
        /// </summary>
        public string Category { get; }

        public APICategoryAttribute(string category)
        {
            Category = category;
        }
    }

    /// <summary>
    /// Exception thrown when an Apps in Toss API call fails.
    /// Use try-catch to handle API errors in a C#-idiomatic way.
    /// </summary>
    public partial class AITException : Exception
    {
        /// <summary>The API name that failed</summary>
        public string APIName { get; }

        /// <summary>Error code for categorization (if available from platform)</summary>
        public string ErrorCode { get; }

        /// <summary>Whether this error is due to platform unavailability (browser environment)</summary>
        public bool IsPlatformUnavailable { get; }

        public AITException(string message) : base(message)
        {
            APIName = "";
            ErrorCode = "";
            IsPlatformUnavailable = CheckPlatformUnavailable(message);
        }

        public AITException(string apiName, string message) : base(message)
        {
            APIName = apiName;
            ErrorCode = "";
            IsPlatformUnavailable = CheckPlatformUnavailable(message);
        }

        public AITException(string apiName, string message, string errorCode) : base(message)
        {
            APIName = apiName;
            ErrorCode = errorCode;
            IsPlatformUnavailable = CheckPlatformUnavailable(message);
        }

        public AITException(string message, Exception innerException) : base(message, innerException)
        {
            APIName = "";
            ErrorCode = "";
            IsPlatformUnavailable = CheckPlatformUnavailable(message);
        }

        private static bool CheckPlatformUnavailable(string message)
        {
            if (string.IsNullOrEmpty(message)) return false;
            // web-framework 3.x의 assertWebViewEnvironment 가드 메시지.
            // 가드 조건은 여전히 window.ReactNativeWebView 이지만 3.0.0-rc 부터
            // 메시지에서 그 단어가 빠지고 한국어 문장으로 바뀌었다
            // ("apps-in-toss 웹뷰 환경이 아니에요. 토스 앱 안에서만 호출할 수 있어요.").
            // 문장 뒷부분 변경에 견디도록 핵심 어구만 부분 매칭한다.
            return message.Contains("웹뷰 환경이 아니") ||
                   // WebGL JS 브리지 객체(window.AppsInToss)가 아직 초기화되지 않았을 때
                   // 발생하는 JS TypeError — 플랫폼 미지원과 동일하게 처리한다.
                   message.Contains("Cannot read properties of undefined");
        }
    }

    /// <summary>
    /// Exception thrown when an Apps in Toss API call exceeds its client-side timeout
    /// (the <c>timeoutMs</c> argument). Only the C# wait is abandoned — the underlying
    /// JavaScript/platform work may still complete, and its late result is discarded.
    /// Inherits <see cref="AITException"/>, so existing <c>catch (AITException)</c> blocks
    /// still handle it; catch <see cref="AITClientTimeoutException"/> to react to timeouts specifically.
    /// </summary>
    public partial class AITClientTimeoutException : AITException
    {
        /// <summary>The client-side timeout, in milliseconds, that elapsed.</summary>
        public int TimeoutMs { get; }

        public AITClientTimeoutException(string apiName, int timeoutMs)
            : base(apiName, $"'{apiName}' timed out after {timeoutMs}ms while waiting for the Apps in Toss bridge response (client-side wait only).", "TIMEOUT")
        {
            TimeoutMs = timeoutMs;
        }
    }

    /// <summary>
    /// options.callbacks 묶음 API에서 JS 콜백이 불릴 때 오는 이벤트 (콜백 이름과 인자).
    /// </summary>
    [Serializable]
    [Preserve]
    public partial class AITCallbackBagEvent
    {
        [Preserve]
        public string Event;

        [Preserve]
        public JsonValue Payload;
    }

    /// <summary>
    /// API response from JavaScript bridge.
    /// Uses explicit success/data/error format to avoid IL2CPP stripping issues.
    /// </summary>
    [Serializable]
    [Preserve]
    public partial class APIResponse
    {
        [Preserve]
        public bool success;
        [Preserve]
        public string data = "";
        [Preserve]
        public string error = "";
        /// <summary>JS Error의 name (예: GetCurrentLocationPermissionError). 일반 Error는 빈 문자열이다.</summary>
        [Preserve]
        public string errorName = "";
    }

    /// <summary>
    /// Apps in Toss SDK Core Infrastructure
    /// Callback management and JavaScript bridge
    /// </summary>
    public partial class AITCore : MonoBehaviour
    {
        private static AITCore _instance;

        /// <summary>
        /// Singleton instance
        /// </summary>
        public static AITCore Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("AITCore");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    _instance = go.AddComponent<AITCore>();
                    UnityEngine.Object.DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // ===================================================================
        // Verbose Logging Switch
        // ===================================================================

        private static bool _verboseLogging = false;

        /// <summary>
        /// Enables verbose SDK-internal logging (raw jslib call/event/response payloads and
        /// AITCore callback routing/registration logs). Defaults to <c>false</c> so production
        /// WebGL builds stay quiet — each <see cref="UnityEngine.Debug.Log"/> call carries a
        /// non-trivial per-call cost on WebGL, and every emitted event otherwise shows up
        /// duplicated across layers in tools like vConsole.
        /// <para>
        /// <see cref="UnityEngine.Debug.LogWarning"/>, <see cref="UnityEngine.Debug.LogError"/>,
        /// and jslib's <c>console.error</c>/<c>console.warn</c> are never gated by this switch —
        /// warnings and errors are always logged regardless of its value.
        /// </para>
        /// <para>
        /// Setting this property also propagates the flag to the JavaScript bridge
        /// (<c>window.__AIT_VERBOSE</c>) on WebGL builds, so the generated jslib's informational
        /// <c>console.log</c> calls follow the same switch. The propagation is a no-op outside
        /// WebGL player builds (Editor, other platforms).
        /// </para>
        /// </summary>
        public static bool VerboseLogging
        {
            get => _verboseLogging;
            set
            {
                _verboseLogging = value;
#if UNITY_WEBGL && !UNITY_EDITOR
                __AITSetVerboseLogging(value ? 1 : 0);
#endif
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AITSetVerboseLogging(int verbose);
#endif

        // Callback storage: success callbacks and error callbacks
        private int _callbackIdCounter = 0;
        private Dictionary<string, Delegate> _callbacks = new Dictionary<string, Delegate>();
        private Dictionary<string, Action<AITException>> _errorCallbacks = new Dictionary<string, Action<AITException>>();

        // Pending client-side timeout coroutines, keyed by callback ID (armed only when timeoutMs > 0).
        private Dictionary<string, Coroutine> _timeoutCoroutines = new Dictionary<string, Coroutine>();

        /// <summary>
        /// Register success and error callbacks, return the callback ID.
        /// Used by async API methods with TaskCompletionSource.
        /// When <paramref name="timeoutMs"/> is greater than 0, a client-side timeout is armed:
        /// if no response arrives within the deadline, the pending callback is removed and the
        /// error callback is invoked with an <see cref="AITClientTimeoutException"/>. A value of 0
        /// (the default) waits indefinitely, preserving the original no-timeout behavior.
        /// </summary>
        public string RegisterCallback<T>(Action<T> onSuccess, Action<AITException> onError, int timeoutMs = 0, string apiName = null)
        {
            string id = $"cb_{_callbackIdCounter++}";
            _callbacks[id] = onSuccess;
            _errorCallbacks[id] = onError;
            if (timeoutMs > 0)
            {
                _timeoutCoroutines[id] = StartCoroutine(TimeoutCoroutine(id, timeoutMs, apiName));
            }
            return id;
        }

        /// <summary>
        /// Register a void callback (no parameters) and return its ID
        /// </summary>
        public string RegisterVoidCallback(Action onSuccess, Action<AITException> onError)
        {
            string id = $"cb_{_callbackIdCounter++}";
            // Wrap Action in Action<object> for storage
            _callbacks[id] = new Action<object>((_) => onSuccess?.Invoke());
            _errorCallbacks[id] = onError;
            return id;
        }

        /// <summary>
        /// Try to get and remove a success callback by ID
        /// </summary>
        public bool TryGetCallback<T>(string callbackId, out Action<T> callback)
        {
            if (_callbacks.TryGetValue(callbackId, out var rawCallback))
            {
                callback = rawCallback as Action<T>;
                _callbacks.Remove(callbackId);
                _errorCallbacks.Remove(callbackId);
                CancelTimeout(callbackId);
                return callback != null;
            }
            callback = null;
            return false;
        }

        /// <summary>
        /// Try to get and remove an error callback by ID
        /// </summary>
        public bool TryGetErrorCallback(string callbackId, out Action<AITException> callback)
        {
            if (_errorCallbacks.TryGetValue(callbackId, out callback))
            {
                _callbacks.Remove(callbackId);
                _errorCallbacks.Remove(callbackId);
                CancelTimeout(callbackId);
                return callback != null;
            }
            callback = null;
            return false;
        }

        /// <summary>
        /// Remove callbacks without invoking them
        /// </summary>
        public void RemoveCallback(string callbackId)
        {
            _callbacks.Remove(callbackId);
            _errorCallbacks.Remove(callbackId);
            CancelTimeout(callbackId);
        }

        /// <summary>
        /// Client-side timeout for a one-shot callback. After the deadline, if the callback is
        /// still pending (no response arrived), removes it and faults the awaiter with an
        /// <see cref="AITClientTimeoutException"/>. Runs on the Unity player loop (WebGL-safe,
        /// single-threaded); WaitForSecondsRealtime is used so the deadline is wall-clock, not
        /// affected by Time.timeScale.
        /// </summary>
        private System.Collections.IEnumerator TimeoutCoroutine(string callbackId, int timeoutMs, string apiName)
        {
            yield return new WaitForSecondsRealtime(timeoutMs / 1000f);
            _timeoutCoroutines.Remove(callbackId);
            // Fire only if the real response has not already resolved this callback.
            if (_errorCallbacks.TryGetValue(callbackId, out var onError))
            {
                _callbacks.Remove(callbackId);
                _errorCallbacks.Remove(callbackId);
                onError?.Invoke(new AITClientTimeoutException(apiName ?? string.Empty, timeoutMs));
            }
        }

        /// <summary>
        /// Cancel a pending timeout coroutine (invoked when the real response arrives or the
        /// callback is removed), so it does not fire after the callback has been resolved.
        /// </summary>
        private void CancelTimeout(string callbackId)
        {
            if (_timeoutCoroutines.TryGetValue(callbackId, out var coroutine))
            {
                if (coroutine != null) StopCoroutine(coroutine);
                _timeoutCoroutines.Remove(callbackId);
            }
        }

        // ===================================================================
        // Event Subscription System (persistent callbacks)
        // ===================================================================

        private int _subscriptionIdCounter = 0;
        private Dictionary<string, Delegate> _subscriptionCallbacks = new Dictionary<string, Delegate>();
        private Dictionary<string, Action<AITException>> _subscriptionErrorCallbacks = new Dictionary<string, Action<AITException>>();

        /// <summary>
        /// Register a subscription callback (not removed after invocation) - for events with data
        /// </summary>
        public string RegisterSubscriptionCallback<T>(Action<T> onEvent, Action<AITException> onError)
        {
            string id = $"sub_{_subscriptionIdCounter++}";
            _subscriptionCallbacks[id] = onEvent;
            if (onError != null) _subscriptionErrorCallbacks[id] = onError;
            return id;
        }

        /// <summary>
        /// Register a subscription callback with specified ID (for nested callback APIs)
        /// </summary>
        public void RegisterSubscriptionCallback<T>(string subscriptionId, Action<T> onEvent, Action<AITException> onError)
        {
            _subscriptionCallbacks[subscriptionId] = onEvent;
            if (onError != null) _subscriptionErrorCallbacks[subscriptionId] = onError;
        }

        /// <summary>
        /// Register a void subscription callback - for events without data (backEvent, entryMessageExited)
        /// </summary>
        public string RegisterVoidSubscriptionCallback(Action onEvent, Action<AITException> onError)
        {
            string id = $"sub_{_subscriptionIdCounter++}";
            _subscriptionCallbacks[id] = onEvent;
            if (onError != null) _subscriptionErrorCallbacks[id] = onError;
            return id;
        }

        /// <summary>
        /// options.callbacks 묶음의 인자 없는 콜백을 호출한다 (TossAds.initialize 등).
        /// </summary>
        internal static void InvokeCallbackBag(Action callback)
        {
            try { callback?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>
        /// options.callbacks 묶음의 콜백을 호출한다. 인자 타입은 콜백 델리게이트에서 추론한다.
        /// </summary>
        internal static void InvokeCallbackBag<T>(Action<T> callback, JsonValue payload)
        {
            if (callback == null) return;
            try
            {
                var value = AITJson.IsNull(payload)
                    ? default(T)
                    : (T)AITJsonCodec.ReadCallbackArg(typeof(T), payload);
                callback(value);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        /// <summary>
        /// Unsubscribe from an event
        /// </summary>
        public void Unsubscribe(string subscriptionId)
        {
            _subscriptionCallbacks.Remove(subscriptionId);
            _subscriptionErrorCallbacks.Remove(subscriptionId);

#if UNITY_WEBGL && !UNITY_EDITOR
            __AITUnsubscribe_Internal(subscriptionId);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AITUnsubscribe_Internal(string subscriptionId);
#endif

        /// <summary>
        /// Called by JavaScript when an event is triggered (persistent callback)
        /// </summary>
        public void OnAITEventCallback(string jsonPayload)
        {
            if (VerboseLogging) Debug.Log($"[AITCore] OnAITEventCallback received: {jsonPayload}");
            try
            {
                var callbackData = AITJsonCodec.R_AITCore_CallbackData(AITJson.Parse(jsonPayload));
                if (VerboseLogging) Debug.Log($"[AITCore] Routing event callback: id={callbackData.CallbackId}, type={callbackData.TypeName}");
                RouteSubscriptionCallback(callbackData.CallbackId, callbackData.TypeName, callbackData.Result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AITCore] Failed to process event callback: {ex.Message}");
            }
        }

        // ===================================================================
        // Visibility State Change Handler
        // ===================================================================

        /// <summary>
        /// Called by JavaScript when browser visibility state changes
        /// </summary>
        [Preserve]
        public void OnVisibilityStateChanged(string jsonPayload)
        {
            if (VerboseLogging) Debug.Log($"[AITCore] OnVisibilityStateChanged received: {jsonPayload}");
            try
            {
                var data = AITJsonCodec.R_AITCore_VisibilityStateData(AITJson.Parse(jsonPayload));
                OnVisibilityStateChangedInternal?.Invoke(data.isVisible);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AITCore] Failed to process visibility state change: {ex.Message}");
            }
        }

        /// <summary>
        /// 내부 가시성 상태 변경 이벤트 (AITVisibilityHelper에서 구독)
        /// </summary>
        internal static event Action<bool> OnVisibilityStateChangedInternal;

        [Serializable]
        [Preserve]
        internal partial class VisibilityStateData
        {
            [Preserve]
            public bool isVisible { get; set; }

            [Preserve]
            public VisibilityStateData() { }
        }

        /// <summary>
        /// Route subscription callback (does NOT remove after invocation)
        /// </summary>
        private void RouteSubscriptionCallback(string callbackId, string typeName, string resultJson)
        {
            if (!_subscriptionCallbacks.TryGetValue(callbackId, out var rawCallback))
            {
                Debug.LogWarning($"[AITCore] Unknown subscription: {callbackId}");
                return;
            }

            var apiResponse = AITJsonCodec.R_APIResponse(AITJson.Parse(resultJson));

            if (apiResponse.success)
            {
                switch (typeName)
                {
                    case "AITCallbackBagEvent":
                        var data_0 = AITJsonCodec.R_AITCallbackBagEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<AITCallbackBagEvent>)?.Invoke(data_0);
                        break;
                    case "ContactsViralEvent":
                        var data_1 = AITJsonCodec.R_ContactsViralEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<ContactsViralEvent>)?.Invoke(data_1);
                        break;
                    case "SubscriptionSuccessEvent":
                        var data_2 = AITJsonCodec.R_SubscriptionSuccessEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<SubscriptionSuccessEvent>)?.Invoke(data_2);
                        break;
                    case "HingeStateChangeEvent":
                        var data_3 = AITJsonCodec.R_HingeStateChangeEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<HingeStateChangeEvent>)?.Invoke(data_3);
                        break;
                    case "SuccessEvent":
                        var data_4 = AITJsonCodec.R_SuccessEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<SuccessEvent>)?.Invoke(data_4);
                        break;
                    case "LoadAdMobEvent":
                        var data_5 = AITJsonCodec.R_LoadAdMobEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<LoadAdMobEvent>)?.Invoke(data_5);
                        break;
                    case "LoadFullScreenAdEvent":
                        var data_6 = AITJsonCodec.R_LoadFullScreenAdEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<LoadFullScreenAdEvent>)?.Invoke(data_6);
                        break;
                    case "Location":
                        var data_7 = AITJsonCodec.R_Location(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<Location>)?.Invoke(data_7);
                        break;
                    case "MotionSensorReading":
                        var data_8 = AITJsonCodec.R_MotionSensorReading(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<MotionSensorReading>)?.Invoke(data_8);
                        break;
                    case "RequestNotificationAgreementOptionsOnEventParam":
                        var data_9 = AITJsonCodec.R_RequestNotificationAgreementOptionsOnEventParam(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<RequestNotificationAgreementOptionsOnEventParam>)?.Invoke(data_9);
                        break;
                    case "SafeAreaInsets":
                        var data_10 = AITJsonCodec.R_SafeAreaInsets(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<SafeAreaInsets>)?.Invoke(data_10);
                        break;
                    case "ShowAdMobEvent":
                        var data_11 = AITJsonCodec.R_ShowAdMobEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<ShowAdMobEvent>)?.Invoke(data_11);
                        break;
                    case "ShowFullScreenAdEvent":
                        var data_12 = AITJsonCodec.R_ShowFullScreenAdEvent(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<ShowFullScreenAdEvent>)?.Invoke(data_12);
                        break;
                    case "TdsNavigationAccessoryEventData":
                        var data_13 = AITJsonCodec.R_TdsNavigationAccessoryEventData(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<TdsNavigationAccessoryEventData>)?.Invoke(data_13);
                        break;
                    case "bool":
                        var data_14 = AITJson.Bool(AITJson.Parse(apiResponse.data));
                        (rawCallback as Action<bool>)?.Invoke(data_14);
                        break;
                    case "void":
                        // Void event - call Action directly
                        (rawCallback as Action)?.Invoke();
                        break;
                    default:
                        Debug.LogWarning($"[AITCore] Unknown subscription type: {typeName}");
                        break;
                }
            }
            else
            {
                if (_subscriptionErrorCallbacks.TryGetValue(callbackId, out var errorCallback))
                {
                    errorCallback?.Invoke(new AITException(typeName, apiResponse.error, apiResponse.errorName));
                }
            }
        }

        /// <summary>
        /// Called by JavaScript when a callback is triggered
        /// This is the entry point for all JavaScript -> Unity callbacks
        /// </summary>
        public void OnAITCallback(string jsonPayload)
        {
            if (VerboseLogging) Debug.Log($"[AITCore] OnAITCallback received: {jsonPayload}");
            try
            {
                var callbackData = AITJsonCodec.R_AITCore_CallbackData(AITJson.Parse(jsonPayload));
                if (VerboseLogging) Debug.Log($"[AITCore] Routing callback: id={callbackData.CallbackId}, type={callbackData.TypeName}");
                RouteCallback(callbackData.CallbackId, callbackData.TypeName, callbackData.Result);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AITCore] Failed to process callback: {ex.Message}");
            }
        }

        /// <summary>
        /// Route callback based on type name.
        /// On success: calls callback with data.
        /// On error: calls error callback with AITException (causes Task to fault).
        /// </summary>
        private void RouteCallback(string callbackId, string typeName, string resultJson)
        {
            // Parse APIResponse first (success/data/error format)
            var apiResponse = AITJsonCodec.R_APIResponse(AITJson.Parse(resultJson));

            switch (typeName)
            {
                case "AlbumItemResponse[]":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<AlbumItemResponse[]>(callbackId, out var callback0) && callback0 != null)
                        {
                            var data0 = AITJson.Arr<AlbumItemResponse>(AITJson.Parse(apiResponse.data), j1 => AITJsonCodec.R_AlbumItemResponse(j1));
                            callback0(data0);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback0) && errorCallback0 != null)
                        {
                            errorCallback0(new AITException("AlbumItemResponse[]", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "AppLoginResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<AppLoginResult>(callbackId, out var callback1) && callback1 != null)
                        {
                            var data1 = AITJsonCodec.R_AppLoginResult(AITJson.Parse(apiResponse.data));
                            callback1(data1);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback1) && errorCallback1 != null)
                        {
                            errorCallback1(new AITException("AppLoginResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "AppsInTossGlobals":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<AppsInTossGlobals>(callbackId, out var callback2) && callback2 != null)
                        {
                            var data2 = AITJsonCodec.R_AppsInTossGlobals(AITJson.Parse(apiResponse.data));
                            callback2(data2);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback2) && errorCallback2 != null)
                        {
                            errorCallback2(new AITException("AppsInTossGlobals", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "AttachBannerResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<AttachBannerResult>(callbackId, out var callback3) && callback3 != null)
                        {
                            var data3 = AITJsonCodec.R_AttachBannerResult(AITJson.Parse(apiResponse.data));
                            callback3(data3);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback3) && errorCallback3 != null)
                        {
                            errorCallback3(new AITException("AttachBannerResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "CheckoutPaymentResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<CheckoutPaymentResult>(callbackId, out var callback4) && callback4 != null)
                        {
                            var data4 = AITJsonCodec.R_CheckoutPaymentResult(AITJson.Parse(apiResponse.data));
                            callback4(data4);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback4) && errorCallback4 != null)
                        {
                            errorCallback4(new AITException("CheckoutPaymentResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "CompletedOrRefundedOrdersResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<CompletedOrRefundedOrdersResult>(callbackId, out var callback5) && callback5 != null)
                        {
                            var data5 = AITJsonCodec.R_CompletedOrRefundedOrdersResult(AITJson.Parse(apiResponse.data));
                            callback5(data5);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback5) && errorCallback5 != null)
                        {
                            errorCallback5(new AITException("CompletedOrRefundedOrdersResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "DeclaredAgeRange":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<DeclaredAgeRange>(callbackId, out var callback6) && callback6 != null)
                        {
                            var data6 = AITJsonCodec.R_DeclaredAgeRange(AITJson.Parse(apiResponse.data));
                            callback6(data6);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback6) && errorCallback6 != null)
                        {
                            errorCallback6(new AITException("DeclaredAgeRange", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "Dictionary<ConsentedUserDataKey, string>":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<Dictionary<ConsentedUserDataKey, string>>(callbackId, out var callback7) && callback7 != null)
                        {
                            var data7 = AITJson.Dict<ConsentedUserDataKey, string>(AITJson.Parse(apiResponse.data), AITJsonCodec.KE_ConsentedUserDataKey, j1 => AITJson.Str(j1));
                            callback7(data7);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback7) && errorCallback7 != null)
                        {
                            errorCallback7(new AITException("Dictionary<ConsentedUserDataKey, string>", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "Dictionary<string, string>":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<Dictionary<string, string>>(callbackId, out var callback8) && callback8 != null)
                        {
                            var data8 = AITJson.Dict<string, string>(AITJson.Parse(apiResponse.data), null, j1 => AITJson.Str(j1));
                            callback8(data8);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback8) && errorCallback8 != null)
                        {
                            errorCallback8(new AITException("Dictionary<string, string>", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ContactResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ContactResult>(callbackId, out var callback9) && callback9 != null)
                        {
                            var data9 = AITJsonCodec.R_ContactResult(AITJson.Parse(apiResponse.data));
                            callback9(data9);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback9) && errorCallback9 != null)
                        {
                            errorCallback9(new AITException("ContactResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GameCenterGameProfileResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GameCenterGameProfileResponse>(callbackId, out var callback10) && callback10 != null)
                        {
                            var data10 = AITJsonCodec.R_GameCenterGameProfileResponse(AITJson.Parse(apiResponse.data));
                            callback10(data10);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback10) && errorCallback10 != null)
                        {
                            errorCallback10(new AITException("GameCenterGameProfileResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetAnonymousKeySuccessResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetAnonymousKeySuccessResponse>(callbackId, out var callback11) && callback11 != null)
                        {
                            var data11 = AITJsonCodec.R_GetAnonymousKeySuccessResponse(AITJson.Parse(apiResponse.data));
                            callback11(data11);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback11) && errorCallback11 != null)
                        {
                            errorCallback11(new AITException("GetAnonymousKeySuccessResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetAnonymousKeyResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetAnonymousKeyResult>(callbackId, out var callback12) && callback12 != null)
                        {
                            var data12 = AITJsonCodec.R_GetAnonymousKeyResult(AITJson.Parse(apiResponse.data));
                            callback12(data12);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback12) && errorCallback12 != null)
                        {
                            errorCallback12(new AITException("GetAnonymousKeyResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetAppsInTossTransferResultResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetAppsInTossTransferResultResponse>(callbackId, out var callback13) && callback13 != null)
                        {
                            var data13 = AITJsonCodec.R_GetAppsInTossTransferResultResponse(AITJson.Parse(apiResponse.data));
                            callback13(data13);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback13) && errorCallback13 != null)
                        {
                            errorCallback13(new AITException("GetAppsInTossTransferResultResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetFoldableDisplayInfoResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetFoldableDisplayInfoResponse>(callbackId, out var callback14) && callback14 != null)
                        {
                            var data14 = AITJsonCodec.R_GetFoldableDisplayInfoResponse(AITJson.Parse(apiResponse.data));
                            callback14(data14);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback14) && errorCallback14 != null)
                        {
                            errorCallback14(new AITException("GetFoldableDisplayInfoResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "IAPGetPendingOrdersResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<IAPGetPendingOrdersResult>(callbackId, out var callback15) && callback15 != null)
                        {
                            var data15 = AITJsonCodec.R_IAPGetPendingOrdersResult(AITJson.Parse(apiResponse.data));
                            callback15(data15);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback15) && errorCallback15 != null)
                        {
                            errorCallback15(new AITException("IAPGetPendingOrdersResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetScreenBrightnessResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetScreenBrightnessResponse>(callbackId, out var callback16) && callback16 != null)
                        {
                            var data16 = AITJsonCodec.R_GetScreenBrightnessResponse(AITJson.Parse(apiResponse.data));
                            callback16(data16);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback16) && errorCallback16 != null)
                        {
                            errorCallback16(new AITException("GetScreenBrightnessResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GetUserKeyForGameResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GetUserKeyForGameResult>(callbackId, out var callback17) && callback17 != null)
                        {
                            var data17 = AITJsonCodec.R_GetUserKeyForGameResult(AITJson.Parse(apiResponse.data));
                            callback17(data17);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback17) && errorCallback17 != null)
                        {
                            errorCallback17(new AITException("GetUserKeyForGameResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GrantPromotionRewardResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GrantPromotionRewardResponse>(callbackId, out var callback18) && callback18 != null)
                        {
                            var data18 = AITJsonCodec.R_GrantPromotionRewardResponse(AITJson.Parse(apiResponse.data));
                            callback18(data18);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback18) && errorCallback18 != null)
                        {
                            errorCallback18(new AITException("GrantPromotionRewardResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "GrantPromotionRewardResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<GrantPromotionRewardResult>(callbackId, out var callback19) && callback19 != null)
                        {
                            var data19 = AITJsonCodec.R_GrantPromotionRewardResult(AITJson.Parse(apiResponse.data));
                            callback19(data19);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback19) && errorCallback19 != null)
                        {
                            errorCallback19(new AITException("GrantPromotionRewardResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "IAPGetProductItemListResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<IAPGetProductItemListResult>(callbackId, out var callback20) && callback20 != null)
                        {
                            var data20 = AITJsonCodec.R_IAPGetProductItemListResult(AITJson.Parse(apiResponse.data));
                            callback20(data20);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback20) && errorCallback20 != null)
                        {
                            errorCallback20(new AITException("IAPGetProductItemListResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "IapSubscriptionInfoResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<IapSubscriptionInfoResponse>(callbackId, out var callback21) && callback21 != null)
                        {
                            var data21 = AITJsonCodec.R_IapSubscriptionInfoResponse(AITJson.Parse(apiResponse.data));
                            callback21(data21);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback21) && errorCallback21 != null)
                        {
                            errorCallback21(new AITException("IapSubscriptionInfoResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ImageResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ImageResponse>(callbackId, out var callback22) && callback22 != null)
                        {
                            var data22 = AITJsonCodec.R_ImageResponse(AITJson.Parse(apiResponse.data));
                            callback22(data22);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback22) && errorCallback22 != null)
                        {
                            errorCallback22(new AITException("ImageResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ImageResponse[]":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ImageResponse[]>(callbackId, out var callback23) && callback23 != null)
                        {
                            var data23 = AITJson.Arr<ImageResponse>(AITJson.Parse(apiResponse.data), j1 => AITJsonCodec.R_ImageResponse(j1));
                            callback23(data23);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback23) && errorCallback23 != null)
                        {
                            errorCallback23(new AITException("ImageResponse[]", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "Location":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<Location>(callbackId, out var callback24) && callback24 != null)
                        {
                            var data24 = AITJsonCodec.R_Location(AITJson.Parse(apiResponse.data));
                            callback24(data24);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback24) && errorCallback24 != null)
                        {
                            errorCallback24(new AITException("Location", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "MigrationGetOriginStorageResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<MigrationGetOriginStorageResult>(callbackId, out var callback25) && callback25 != null)
                        {
                            var data25 = AITJsonCodec.R_MigrationGetOriginStorageResult(AITJson.Parse(apiResponse.data));
                            callback25(data25);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback25) && errorCallback25 != null)
                        {
                            errorCallback25(new AITException("MigrationGetOriginStorageResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "RequestTossPayPaysBillingResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<RequestTossPayPaysBillingResult>(callbackId, out var callback26) && callback26 != null)
                        {
                            var data26 = AITJsonCodec.R_RequestTossPayPaysBillingResult(AITJson.Parse(apiResponse.data));
                            callback26(data26);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback26) && errorCallback26 != null)
                        {
                            errorCallback26(new AITException("RequestTossPayPaysBillingResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "SafeAreaInsets":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<SafeAreaInsets>(callbackId, out var callback27) && callback27 != null)
                        {
                            var data27 = AITJsonCodec.R_SafeAreaInsets(AITJson.Parse(apiResponse.data));
                            callback27(data27);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback27) && errorCallback27 != null)
                        {
                            errorCallback27(new AITException("SafeAreaInsets", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ScanCodeResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ScanCodeResult>(callbackId, out var callback28) && callback28 != null)
                        {
                            var data28 = AITJsonCodec.R_ScanCodeResult(AITJson.Parse(apiResponse.data));
                            callback28(data28);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback28) && errorCallback28 != null)
                        {
                            errorCallback28(new AITException("ScanCodeResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ScreenSetAwakeModeResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ScreenSetAwakeModeResult>(callbackId, out var callback29) && callback29 != null)
                        {
                            var data29 = AITJsonCodec.R_ScreenSetAwakeModeResult(AITJson.Parse(apiResponse.data));
                            callback29(data29);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback29) && errorCallback29 != null)
                        {
                            errorCallback29(new AITException("ScreenSetAwakeModeResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ScreenSetSecureResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ScreenSetSecureResult>(callbackId, out var callback30) && callback30 != null)
                        {
                            var data30 = AITJsonCodec.R_ScreenSetSecureResult(AITJson.Parse(apiResponse.data));
                            callback30(data30);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback30) && errorCallback30 != null)
                        {
                            errorCallback30(new AITException("ScreenSetSecureResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "SetScreenAwakeModeResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<SetScreenAwakeModeResult>(callbackId, out var callback31) && callback31 != null)
                        {
                            var data31 = AITJsonCodec.R_SetScreenAwakeModeResult(AITJson.Parse(apiResponse.data));
                            callback31(data31);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback31) && errorCallback31 != null)
                        {
                            errorCallback31(new AITException("SetScreenAwakeModeResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "SetSecureScreenResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<SetSecureScreenResult>(callbackId, out var callback32) && callback32 != null)
                        {
                            var data32 = AITJsonCodec.R_SetSecureScreenResult(AITJson.Parse(apiResponse.data));
                            callback32(data32);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback32) && errorCallback32 != null)
                        {
                            errorCallback32(new AITException("SetSecureScreenResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "StartAppsInTossTransferResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<StartAppsInTossTransferResponse>(callbackId, out var callback33) && callback33 != null)
                        {
                            var data33 = AITJsonCodec.R_StartAppsInTossTransferResponse(AITJson.Parse(apiResponse.data));
                            callback33(data33);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback33) && errorCallback33 != null)
                        {
                            errorCallback33(new AITException("StartAppsInTossTransferResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "SubmitGameCenterLeaderBoardScoreResponse":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<SubmitGameCenterLeaderBoardScoreResponse>(callbackId, out var callback34) && callback34 != null)
                        {
                            var data34 = AITJsonCodec.R_SubmitGameCenterLeaderBoardScoreResponse(AITJson.Parse(apiResponse.data));
                            callback34(data34);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback34) && errorCallback34 != null)
                        {
                            errorCallback34(new AITException("SubmitGameCenterLeaderBoardScoreResponse", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "TransferBankCodesResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<TransferBankCodesResult>(callbackId, out var callback35) && callback35 != null)
                        {
                            var data35 = AITJsonCodec.R_TransferBankCodesResult(AITJson.Parse(apiResponse.data));
                            callback35(data35);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback35) && errorCallback35 != null)
                        {
                            errorCallback35(new AITException("TransferBankCodesResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "UserCreateAnonymousKeyAuthCodeResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<UserCreateAnonymousKeyAuthCodeResult>(callbackId, out var callback36) && callback36 != null)
                        {
                            var data36 = AITJsonCodec.R_UserCreateAnonymousKeyAuthCodeResult(AITJson.Parse(apiResponse.data));
                            callback36(data36);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback36) && errorCallback36 != null)
                        {
                            errorCallback36(new AITException("UserCreateAnonymousKeyAuthCodeResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "ViralGetCampaignResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<ViralGetCampaignResult>(callbackId, out var callback37) && callback37 != null)
                        {
                            var data37 = AITJsonCodec.R_ViralGetCampaignResult(AITJson.Parse(apiResponse.data));
                            callback37(data37);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback37) && errorCallback37 != null)
                        {
                            errorCallback37(new AITException("ViralGetCampaignResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "bool?":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<bool?>(callbackId, out var callback38) && callback38 != null)
                        {
                            var data38 = AITJson.BoolN(AITJson.Parse(apiResponse.data));
                            callback38(data38);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback38) && errorCallback38 != null)
                        {
                            errorCallback38(new AITException("bool?", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "double?":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<double?>(callbackId, out var callback39) && callback39 != null)
                        {
                            var data39 = AITJson.DblN(AITJson.Parse(apiResponse.data));
                            callback39(data39);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var errorCallback39) && errorCallback39 != null)
                        {
                            errorCallback39(new AITException("double?", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "AppUpdateDialogResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<AppUpdateDialogResult>(callbackId, out var enumCb_AppUpdateDialogResult) && enumCb_AppUpdateDialogResult != null)
                        {
                            try
                            {
                                // enum 파싱: EnumMember 와이어 값 인식 (숫자로 시작하는 값 포함). 따옴표 없이 와도 받는다.
                                var enumStr_AppUpdateDialogResult = apiResponse.data.Trim();
                                if (!enumStr_AppUpdateDialogResult.StartsWith("\""))
                                {
                                    enumStr_AppUpdateDialogResult = "\"" + enumStr_AppUpdateDialogResult + "\"";
                                }
                                var parsed_AppUpdateDialogResult = AITJsonCodec.RE_AppUpdateDialogResult(AITJson.Parse(enumStr_AppUpdateDialogResult));
                                if (!parsed_AppUpdateDialogResult.HasValue) throw new FormatException("unknown value");
                                var enumVal_AppUpdateDialogResult = parsed_AppUpdateDialogResult.Value;
                                enumCb_AppUpdateDialogResult(enumVal_AppUpdateDialogResult);
                            }
                            catch (Exception ex_AppUpdateDialogResult)
                            {
                                Debug.LogWarning("[AITCore] Failed to parse enum AppUpdateDialogResult: " + apiResponse.data + " (" + ex_AppUpdateDialogResult.Message + ")");
                                // 파싱 실패 시 에러 콜백 호출하여 Task 완료
                                if (TryGetErrorCallback(callbackId, out var parseErrCb_AppUpdateDialogResult) && parseErrCb_AppUpdateDialogResult != null)
                                {
                                    parseErrCb_AppUpdateDialogResult(new AITException("AppUpdateDialogResult", "Failed to parse enum value: " + apiResponse.data));
                                }
                            }
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var enumErrCb_AppUpdateDialogResult) && enumErrCb_AppUpdateDialogResult != null)
                        {
                            enumErrCb_AppUpdateDialogResult(new AITException("AppUpdateDialogResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "NetworkStatus":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<NetworkStatus>(callbackId, out var enumCb_NetworkStatus) && enumCb_NetworkStatus != null)
                        {
                            try
                            {
                                // enum 파싱: EnumMember 와이어 값 인식 (숫자로 시작하는 값 포함). 따옴표 없이 와도 받는다.
                                var enumStr_NetworkStatus = apiResponse.data.Trim();
                                if (!enumStr_NetworkStatus.StartsWith("\""))
                                {
                                    enumStr_NetworkStatus = "\"" + enumStr_NetworkStatus + "\"";
                                }
                                var parsed_NetworkStatus = AITJsonCodec.RE_NetworkStatus(AITJson.Parse(enumStr_NetworkStatus));
                                if (!parsed_NetworkStatus.HasValue) throw new FormatException("unknown value");
                                var enumVal_NetworkStatus = parsed_NetworkStatus.Value;
                                enumCb_NetworkStatus(enumVal_NetworkStatus);
                            }
                            catch (Exception ex_NetworkStatus)
                            {
                                Debug.LogWarning("[AITCore] Failed to parse enum NetworkStatus: " + apiResponse.data + " (" + ex_NetworkStatus.Message + ")");
                                // 파싱 실패 시 에러 콜백 호출하여 Task 완료
                                if (TryGetErrorCallback(callbackId, out var parseErrCb_NetworkStatus) && parseErrCb_NetworkStatus != null)
                                {
                                    parseErrCb_NetworkStatus(new AITException("NetworkStatus", "Failed to parse enum value: " + apiResponse.data));
                                }
                            }
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var enumErrCb_NetworkStatus) && enumErrCb_NetworkStatus != null)
                        {
                            enumErrCb_NetworkStatus(new AITException("NetworkStatus", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "PermissionDialogResult":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<PermissionDialogResult>(callbackId, out var enumCb_PermissionDialogResult) && enumCb_PermissionDialogResult != null)
                        {
                            try
                            {
                                // enum 파싱: EnumMember 와이어 값 인식 (숫자로 시작하는 값 포함). 따옴표 없이 와도 받는다.
                                var enumStr_PermissionDialogResult = apiResponse.data.Trim();
                                if (!enumStr_PermissionDialogResult.StartsWith("\""))
                                {
                                    enumStr_PermissionDialogResult = "\"" + enumStr_PermissionDialogResult + "\"";
                                }
                                var parsed_PermissionDialogResult = AITJsonCodec.RE_PermissionDialogResult(AITJson.Parse(enumStr_PermissionDialogResult));
                                if (!parsed_PermissionDialogResult.HasValue) throw new FormatException("unknown value");
                                var enumVal_PermissionDialogResult = parsed_PermissionDialogResult.Value;
                                enumCb_PermissionDialogResult(enumVal_PermissionDialogResult);
                            }
                            catch (Exception ex_PermissionDialogResult)
                            {
                                Debug.LogWarning("[AITCore] Failed to parse enum PermissionDialogResult: " + apiResponse.data + " (" + ex_PermissionDialogResult.Message + ")");
                                // 파싱 실패 시 에러 콜백 호출하여 Task 완료
                                if (TryGetErrorCallback(callbackId, out var parseErrCb_PermissionDialogResult) && parseErrCb_PermissionDialogResult != null)
                                {
                                    parseErrCb_PermissionDialogResult(new AITException("PermissionDialogResult", "Failed to parse enum value: " + apiResponse.data));
                                }
                            }
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var enumErrCb_PermissionDialogResult) && enumErrCb_PermissionDialogResult != null)
                        {
                            enumErrCb_PermissionDialogResult(new AITException("PermissionDialogResult", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "PermissionStatus":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<PermissionStatus>(callbackId, out var enumCb_PermissionStatus) && enumCb_PermissionStatus != null)
                        {
                            try
                            {
                                // enum 파싱: EnumMember 와이어 값 인식 (숫자로 시작하는 값 포함). 따옴표 없이 와도 받는다.
                                var enumStr_PermissionStatus = apiResponse.data.Trim();
                                if (!enumStr_PermissionStatus.StartsWith("\""))
                                {
                                    enumStr_PermissionStatus = "\"" + enumStr_PermissionStatus + "\"";
                                }
                                var parsed_PermissionStatus = AITJsonCodec.RE_PermissionStatus(AITJson.Parse(enumStr_PermissionStatus));
                                if (!parsed_PermissionStatus.HasValue) throw new FormatException("unknown value");
                                var enumVal_PermissionStatus = parsed_PermissionStatus.Value;
                                enumCb_PermissionStatus(enumVal_PermissionStatus);
                            }
                            catch (Exception ex_PermissionStatus)
                            {
                                Debug.LogWarning("[AITCore] Failed to parse enum PermissionStatus: " + apiResponse.data + " (" + ex_PermissionStatus.Message + ")");
                                // 파싱 실패 시 에러 콜백 호출하여 Task 완료
                                if (TryGetErrorCallback(callbackId, out var parseErrCb_PermissionStatus) && parseErrCb_PermissionStatus != null)
                                {
                                    parseErrCb_PermissionStatus(new AITException("PermissionStatus", "Failed to parse enum value: " + apiResponse.data));
                                }
                            }
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var enumErrCb_PermissionStatus) && enumErrCb_PermissionStatus != null)
                        {
                            enumErrCb_PermissionStatus(new AITException("PermissionStatus", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "string":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<string>(callbackId, out var stringCallback) && stringCallback != null)
                        {
                            // JSON 문자열에서 실제 문자열 추출 (따옴표 제거)
                            var stringData = apiResponse.data;
                            if (stringData.StartsWith("\"") && stringData.EndsWith("\"") && stringData.Length >= 2)
                            {
                                stringData = AITJson.Str(AITJson.Parse(stringData));
                            }
                            stringCallback(stringData);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var stringErrorCallback) && stringErrorCallback != null)
                        {
                            stringErrorCallback(new AITException("string", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "bool":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<bool>(callbackId, out var boolCallback) && boolCallback != null)
                        {
                            // JSON에서 bool 파싱
                            var boolStr = apiResponse.data.Trim().ToLower();
                            var boolData = boolStr == "true";
                            boolCallback(boolData);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var boolErrorCallback) && boolErrorCallback != null)
                        {
                            boolErrorCallback(new AITException("bool", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "double":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<double>(callbackId, out var doubleCallback) && doubleCallback != null)
                        {
                            // JSON에서 double 파싱
                            double.TryParse(apiResponse.data.Trim(), out var doubleData);
                            doubleCallback(doubleData);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var doubleErrorCallback) && doubleErrorCallback != null)
                        {
                            doubleErrorCallback(new AITException("double", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "void":
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<object>(callbackId, out var voidCallback) && voidCallback != null)
                        {
                            voidCallback(null);
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var voidErrorCallback) && voidErrorCallback != null)
                        {
                            voidErrorCallback(new AITException("void", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;
                case "System.Action":
                    // Disposer function return type - resolve Task with no-op Action
                    if (apiResponse.success)
                    {
                        if (TryGetCallback<System.Action>(callbackId, out var actionCallback) && actionCallback != null)
                        {
                            // Return an empty disposer - actual unsubscription handled by SDK
                            actionCallback(() => { });
                        }
                    }
                    else
                    {
                        if (TryGetErrorCallback(callbackId, out var actionErrorCallback) && actionErrorCallback != null)
                        {
                            actionErrorCallback(new AITException("System.Action", apiResponse.error, apiResponse.errorName));
                        }
                    }
                    break;

                default:
                    Debug.LogWarning($"[AITCore] Unknown callback type: {typeName}");
                    break;
            }
        }

        /// <summary>
        /// Callback payload from JavaScript
        /// </summary>
        [Serializable]
        [Preserve]
        public partial class CallbackData
        {
            [Preserve]
            public string CallbackId = "";
            [Preserve]
            public string TypeName = "";
            [Preserve]
            public string Result = "";
        }

        // ===================================================================
        // Nested Callback System (processProductGrant 등 options 내부 콜백)
        // ===================================================================

        private Dictionary<string, Delegate> _nestedCallbacks = new Dictionary<string, Delegate>();

        /// <summary>
        /// Register a nested callback (e.g., processProductGrant in IAPCreateOneTimePurchaseOrder).
        /// The callback returns its result synchronously. In Unity WebGL the native payment
        /// overlay freezes the player loop, so an async callback's continuation could never
        /// resume; the callback must decide from in-memory state and return immediately.
        /// Server verification and delivery happen later, in onEvent, where frames run again.
        /// </summary>
        /// <param name="subscriptionId">Parent subscription ID</param>
        /// <param name="callbackName">Callback name (e.g., "processProductGrant")</param>
        /// <param name="callback">Callback function (Func&lt;T, TResult&gt;)</param>
        public void RegisterNestedCallback<TParam, TResult>(string subscriptionId, string callbackName, Func<TParam, TResult> callback)
        {
            var key = $"{subscriptionId}_{callbackName}";
            // Wrap the callback to accept a JSON string and return bool
            Func<string, bool> wrapper = (string jsonData) => {
                try
                {
                    var parsed = AITJson.Parse(jsonData);
                    var param = AITJson.IsNull(parsed)
                        ? default(TParam)
                        : (TParam)AITJsonCodec.ReadCallbackArg(typeof(TParam), parsed);
                    var result = callback(param);
                    // Convert result to bool (handles bool, object, etc.)
                    if (result is bool boolResult) return boolResult;
                    return result != null;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[AITCore] Nested callback error: {ex.Message}");
                    return false;
                }
            };
            _nestedCallbacks[key] = wrapper;
            if (VerboseLogging) Debug.Log($"[AITCore] Registered nested callback: {key}");
        }

        /// <summary>
        /// Remove all nested callbacks for a subscription
        /// </summary>
        public void RemoveNestedCallbacks(string subscriptionId)
        {
            var keysToRemove = new List<string>();
            foreach (var key in _nestedCallbacks.Keys)
            {
                if (key.StartsWith(subscriptionId + "_"))
                {
                    keysToRemove.Add(key);
                }
            }
            foreach (var key in keysToRemove)
            {
                _nestedCallbacks.Remove(key);
                if (VerboseLogging) Debug.Log($"[AITCore] Removed nested callback: {key}");
            }
        }

        /// <summary>
        /// Called by JavaScript when a nested callback is triggered.
        /// JavaScript waits for the result via RespondToNestedCallback. The callback runs
        /// and responds synchronously, on the same stack as Unity's SendMessage -- so the
        /// response reaches JavaScript even while the payment overlay has frozen the player
        /// loop, without relying on any continuation resuming.
        /// </summary>
        public void OnNestedCallback(string jsonPayload)
        {
            if (VerboseLogging) Debug.Log($"[AITCore] OnNestedCallback received: {jsonPayload}");
            NestedCallbackRequest request;
            try
            {
                request = AITJsonCodec.R_AITCore_NestedCallbackRequest(AITJson.Parse(jsonPayload));
            }
            catch (Exception ex)
            {
                // Cannot parse the payload, so there is no RequestId to respond to.
                Debug.LogError($"[AITCore] Failed to parse nested callback: {ex.Message}");
                return;
            }

            var key = $"{request.CallbackId}_{request.CallbackName}";
            if (_nestedCallbacks.TryGetValue(key, out var rawCallback)
                && rawCallback is Func<string, bool> callback)
            {
                bool result;
                try
                {
                    result = callback(request.Data);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[AITCore] Nested callback dispatch error: {ex.Message}");
                    result = false;
                }
                RespondToNestedCallback(request.RequestId, result);
            }
            else
            {
                // The platform asked a question nobody is listening to, and the only
                // answer we can give is a rejection. For processProductGrant that rejects
                // a payment that already went through, so name the consequence -- a bare
                // "unknown callback: key" reads like a harmless warning.
                var detail = request.CallbackName == "processProductGrant"
                    ? "The payment already succeeded, so the product will NOT be granted and the user may see a refund notice. "
                      + "Set ProcessProductGrant on the order options and return the grant decision (e.g. _ => true); "
                      + "verify and deliver later in onEvent."
                    : "It was either never set on the options, or its subscription was already cancelled.";
                Debug.LogError(
                    $"[AITCore] Nested callback '{request.CallbackName}' is not registered (id: {request.CallbackId}); "
                    + $"responding false. {detail}");
                RespondToNestedCallback(request.RequestId, false);
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void __AITRespondToNestedCallback(string requestId, int result);
#endif

        /// <summary>
        /// Send result back to JavaScript for a nested callback
        /// </summary>
        private void RespondToNestedCallback(string requestId, bool result)
        {
            if (VerboseLogging) Debug.Log($"[AITCore] RespondToNestedCallback: {requestId} = {result}");
#if UNITY_WEBGL && !UNITY_EDITOR
            __AITRespondToNestedCallback(requestId, result ? 1 : 0);
#endif
        }

        /// <summary>
        /// Nested callback request from JavaScript
        /// </summary>
        [Serializable]
        [Preserve]
        public partial class NestedCallbackRequest
        {
            [Preserve]
            public string RequestId = "";
            [Preserve]
            public string CallbackId = "";
            [Preserve]
            public string CallbackName = "";
            [Preserve]
            public string Data = "";
        }

    }

    // ===================================================================
    // Event Data Types
    // ===================================================================

    /// <summary>
    /// TdsEvent navigationAccessoryEvent 데이터
    /// </summary>
    [Serializable]
    [Preserve]
    public partial class TdsNavigationAccessoryEventData
    {
        [Preserve]
        public string Id;
    }
}
