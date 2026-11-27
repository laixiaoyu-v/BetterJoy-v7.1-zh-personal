using System.Collections.Generic;

namespace BetterJoyForCemu
{
    internal sealed class GyroModeProfile
    {
        internal readonly string Mode;
        internal readonly GyroActivation Activation;
        private readonly Dictionary<string, string> bindings;

        internal GyroModeProfile(string mode, Dictionary<string, string> bindings, GyroActivation previousActivation)
        {
            Mode = mode;
            this.bindings = bindings;
            string activation = bindings["active_gyro"];
            Activation = previousActivation != null && previousActivation.Binding == activation
                ? previousActivation : new GyroActivation(activation);
        }

        internal string GetBinding(string action)
        {
            return bindings[action];
        }

        internal GyroModeProfile WithBinding(string action, string value)
        {
            if (bindings[action] == value)
                return this;
            var updated = new Dictionary<string, string>(bindings);
            updated[action] = value;
            return new GyroModeProfile(Mode, updated, Activation);
        }
    }

    internal sealed class GyroActivation
    {
        internal readonly string Binding;
        internal volatile bool ExternalButtonDown;

        internal GyroActivation(string binding)
        {
            Binding = binding;
        }
    }
}
