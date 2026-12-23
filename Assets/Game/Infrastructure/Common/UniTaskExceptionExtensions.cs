using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>待機できないイベント境界で非同期処理の例外を扱う。</summary>
    public static class UniTaskExceptionExtensions
    {
        // await できないイベント境界だけで使う。想定外のキャンセルも記録する。
        /// <summary>所有者の寿命に伴うキャンセルだけを除き、失敗をログに残す。</summary>
        public static void ForgetSafely(this UniTask task, CancellationToken lifetime,
            UnityEngine.Object context = null)
        {
            task.Forget(error =>
            {
                if (error is OperationCanceledException && lifetime.IsCancellationRequested)
                {
                    return;
                }
                Debug.LogException(error, context);
            });
        }
    }
}
