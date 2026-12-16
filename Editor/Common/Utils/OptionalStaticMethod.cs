using System;
using System.Reflection;

namespace dev.limitex.avatar.compressor.editor
{
    /// <summary>
    /// A public static method on an optional, external package, resolved once by reflection so the
    /// project compiles and runs whether or not that package is installed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the shared mechanism for integrations with packages that cannot be compile-time
    /// dependencies (see <c>Editor/TextureCompressor/Integrations</c>). It uses reflection
    /// because asmdef Version Defines only react to packages registered in a manifest, and
    /// packages such as lilToon are also installed as a <c>.unitypackage</c> straight into
    /// <c>Assets/</c>. With reflection, a change in the external API only turns the feature off
    /// and never breaks compilation of the user's project.
    /// </para>
    /// <para>
    /// <see cref="Status"/> tells callers whether the package is missing, which is normal and
    /// needs no message, or installed but incompatible, which deserves a warning. A failed
    /// invocation disables the method for the lifetime of this instance and
    /// <see cref="IsAvailable"/> becomes false. A broken external API then produces only one
    /// warning. Callers usually create one instance per build, which limits the disable to that
    /// build.
    /// </para>
    /// </remarks>
    internal sealed class OptionalStaticMethod
    {
        internal enum ResolutionStatus
        {
            /// <summary>The declaring type does not exist, so the package is not installed.</summary>
            TypeNotFound,

            /// <summary>
            /// The type exists but no method matches, so the installed version is incompatible.
            /// </summary>
            MethodNotFound,

            Resolved,
        }

        private MethodInfo _method;

        public OptionalStaticMethod(
            string typeName,
            string methodName,
            params Type[] parameterTypes
        )
        {
            Type type = FindType(typeName);
            if (type == null)
            {
                Status = ResolutionStatus.TypeNotFound;
                return;
            }

            _method = type.GetMethod(
                methodName,
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: parameterTypes ?? Type.EmptyTypes,
                modifiers: null
            );
            Status = _method != null ? ResolutionStatus.Resolved : ResolutionStatus.MethodNotFound;
        }

        /// <summary>
        /// The result of resolving the method in the constructor. A later invocation failure
        /// turns <see cref="IsAvailable"/> false but leaves this value unchanged, so it only
        /// tells whether the package was there and whether its API matched.
        /// </summary>
        public ResolutionStatus Status { get; }

        /// <summary>
        /// True when resolution succeeded and no invocation has failed yet.
        /// </summary>
        public bool IsAvailable => _method != null;

        /// <summary>
        /// Returns false without invoking when <see cref="IsAvailable"/> is false, and
        /// <paramref name="error"/> stays null. When the call throws, the method is disabled
        /// for the lifetime of this instance and <paramref name="error"/> holds the unwrapped
        /// exception so the caller can log it once.
        /// </summary>
        public bool TryInvoke(object[] arguments, out object result, out Exception error)
        {
            result = null;
            error = null;

            if (_method == null)
                return false;

            try
            {
                result = _method.Invoke(null, arguments);
                return true;
            }
            catch (Exception ex)
            {
                _method = null;
                error = ex.InnerException ?? ex;
                return false;
            }
        }

        /// <summary>
        /// Searches every loaded assembly and returns null when the package is not installed.
        /// Integrations also call it directly when they need more than a static method from the
        /// package, such as reading a constant field.
        /// </summary>
        public static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, throwOnError: false);
                if (type != null)
                    return type;
            }
            return null;
        }
    }
}
