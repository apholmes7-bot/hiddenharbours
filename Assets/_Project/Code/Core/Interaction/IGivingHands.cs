using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Hands that take a thing another module keeps, and give it back to a place of its own (a bowl off a stack, onto a
    /// table). Both move the thing at once, so they belong inside the deed a reach does at contact (<see cref="HandActs"/>).
    /// False = refused, and nothing changed.
    /// </summary>
    public interface IGivingHands : ICarrier
    {
        bool TryTake(ICarriable thing);

        /// <summary>Out of the hands and under <paramref name="holder"/>, at its point.</summary>
        bool TryGive(ICarriable thing, Transform holder);
    }
}
