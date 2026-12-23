using System.Collections.Generic;

namespace Apos.Gui {
    /// <summary>
    /// Keeps a component's value and your variable the same. Whichever changed last wins.
    /// Keep one in each component that edits a value, and call <see cref="Sync"/> when the component is put.
    /// </summary>
    public struct SyncedValue<T> {
        /// <summary>True when the last <see cref="Sync"/> got a new value from the component.</summary>
        public bool Changed { get; private set; }

        /// <summary>
        /// Picks between your variable and the component's value, then writes the pick to your variable.
        /// </summary>
        /// <param name="yours">The variable that was passed to the component.</param>
        /// <param name="held">The value the component holds.</param>
        /// <param name="isFocused">
        /// While focused, the component keeps its value when your code rounds it or doesn't accept it, so that small steps add up and
        /// half typed text stays. Otherwise the component shows your variable.
        /// </param>
        /// <returns>The value the component should hold. Store it as is, otherwise the difference counts as a change.</returns>
        public T Sync(ref T yours, T held, bool isFocused) {
            EqualityComparer<T> comparer = EqualityComparer<T>.Default;
            bool wasChanged = Changed;
            Changed = _isSet && !comparer.Equals(held, _held);

            // A different value right after a change is your code rounding it.
            bool isYours = !_isSet || !Changed && (!isFocused || !wasChanged && !comparer.Equals(yours, _yours));

            _yours = yours;
            _held = isYours ? yours : held;
            _isSet = true;

            yours = _held;
            return _held;
        }

        /// <summary>What your variable was in the last <see cref="Sync"/>, before it got written to.</summary>
        private T _yours;
        /// <summary>What the component was told to hold in the last <see cref="Sync"/>.</summary>
        private T _held;
        private bool _isSet;
    }
}
