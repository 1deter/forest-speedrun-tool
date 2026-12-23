using System.Reflection;

namespace ForestOverlay.Data
{
    /// A game method with one `out` parameter and nothing else, called by
    /// reflection many times a second. Each has an argument array of its own:
    /// the last answer stays in it, and one of another type in that place
    /// makes the call throw.
    public sealed class OutCall
    {
        private readonly MethodInfo _method;
        private readonly object[] _args = new object[1];

        public OutCall(MethodInfo method) { _method = method; }

        /// What the last call returned.
        public object Result;

        /// The value the method put out.
        public object On(object target)
        {
            Result = _method.Invoke(target, _args);
            return _args[0];
        }
    }
}
