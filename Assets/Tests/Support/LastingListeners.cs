using System;
using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Support
{
    /// <summary>
    /// What listens for the whole play session, put back when a test is done with a channel.
    ///
    /// <para><see cref="EventBus.Clear{T}"/> drops every handler, also those of services that install
    /// themselves once per launch (the licence wallet, the save, the bed's answer) and never subscribe again.
    /// A test that needs a quiet channel takes it here and puts it back in its teardown, or every later class
    /// in the run meets a game that no longer hears itself being loaded.</para>
    /// </summary>
    public sealed class LastingListeners
    {
        private readonly List<Action> _putBack = new List<Action>();

        /// <summary>Remember who listens to <typeparamref name="T"/> and leave them listening.</summary>
        public LastingListeners Keep<T>()
        {
            Delegate[] had = Handlers<T>();
            _putBack.Add(() =>
            {
                EventBus.Clear<T>();
                foreach (Delegate h in had)
                    if (!(h.Target is UnityEngine.Object o) || o != null) EventBus.Subscribe((Action<T>)h);
            });
            return this;
        }

        /// <summary>Remember who listens to <typeparamref name="T"/> and empty the channel for the test.</summary>
        public LastingListeners Take<T>()
        {
            Keep<T>();
            EventBus.Clear<T>();
            return this;
        }

        /// <summary>Each channel as it was found: the test's own handlers gone, the lasting ones back, except
        /// those whose object has been destroyed since.</summary>
        public void PutBack()
        {
            for (int i = _putBack.Count - 1; i >= 0; i--) _putBack[i]();
            _putBack.Clear();
        }

        private static Delegate[] Handlers<T>()
        {
            Type channel = typeof(EventBus).GetNestedType("Channel`1", BindingFlags.NonPublic);
            FieldInfo handlers = channel?.MakeGenericType(typeof(T)).GetField("Handlers", BindingFlags.Public | BindingFlags.Static);
            if (handlers == null) throw new InvalidOperationException("EventBus no longer keeps its handlers in Channel<T>.Handlers");
            return ((Delegate)handlers.GetValue(null))?.GetInvocationList() ?? Array.Empty<Delegate>();
        }
    }
}
