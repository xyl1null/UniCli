using UnityEditor;

namespace UniCli.Server.Editor
{
    /// <summary>
    /// Bridges the legacy int instance-id wire protocol to the Unity 6000.3+ EntityId APIs.
    ///
    /// Unity 6000.5 promoted <c>Object.GetInstanceID()</c> and
    /// <c>EditorUtility.InstanceIDToObject(int)</c> from obsolete warnings to obsolete-as-error
    /// (CS0619), which cannot be silenced with <c>#pragma</c>. The UniCli protocol exposes the
    /// instance id to the CLI client as an <c>int</c>, so we keep emitting and consuming that
    /// exact value rather than widening the wire format.
    /// </summary>
    internal static class EntityIdCompat
    {
        /// <summary>
        /// Returns the legacy int instance id for an object. The instance id is the low 32 bits
        /// of the object's <see cref="UnityEngine.EntityId"/>; <c>EntityId.GetHashCode()</c>
        /// returns exactly those bits via a non-obsolete path, matching the value the old
        /// <c>Object.GetInstanceID()</c> produced.
        /// </summary>
        public static int ToInstanceId(UnityEngine.Object obj)
        {
            return obj == null ? 0 : obj.GetEntityId().GetHashCode();
        }

        /// <summary>
        /// Resolves an object from a legacy int instance id. Mirrors Unity's own (now obsolete)
        /// <c>EditorUtility.InstanceIDToObject(int)</c>, which forwards to
        /// <c>EntityIdToObject(EntityId.FromULong((uint)id))</c>. Zero-extending the legacy
        /// 32-bit value preserves its raw bits without using Unity's obsolete int conversion.
        /// </summary>
        public static UnityEngine.Object FromInstanceId(int instanceId)
        {
            return EditorUtility.EntityIdToObject(
                UnityEngine.EntityId.FromULong(unchecked((uint)instanceId)));
        }
    }
}
