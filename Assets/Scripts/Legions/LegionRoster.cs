using System;
using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Legions
{
    /// <summary>
    /// Registry of every active legion member, grouped by legion and as one flat list.
    /// </summary>
    public static class LegionRoster
    {
        private static readonly Dictionary<LegionDefinition, List<ILegionMember>> _members =
            new Dictionary<LegionDefinition, List<ILegionMember>>();

        private static readonly List<ILegionMember> _allMembers = new List<ILegionMember>();

        public static event Action<ILegionMember> MemberRegistered;
        public static event Action<ILegionMember> MemberUnregistered;

        /// <summary>
        /// Every registered member of every legion.
        /// </summary>
        public static IReadOnlyList<ILegionMember> AllMembers => _allMembers;

        public static IReadOnlyList<ILegionMember> GetMembers(LegionDefinition legion)
        {
            if (legion != null && _members.TryGetValue(legion, out List<ILegionMember> members))
                return members;

            return Array.Empty<ILegionMember>();
        }

        public static void Register(ILegionMember member)
        {
            LegionDefinition legion = member != null ? member.Legion : null;

            if (legion == null)
                return;

            if (!_members.TryGetValue(legion, out List<ILegionMember> members))
            {
                members = new List<ILegionMember>();
                _members.Add(legion, members);
            }

            if (members.Contains(member))
                return;

            members.Add(member);
            _allMembers.Add(member);
            MemberRegistered?.Invoke(member);
        }

        public static void Unregister(ILegionMember member)
        {
            LegionDefinition legion = member != null ? member.Legion : null;

            if (legion == null || !_members.TryGetValue(legion, out List<ILegionMember> members) || !members.Remove(member))
                return;

            _allMembers.Remove(member);
            MemberUnregistered?.Invoke(member);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _members.Clear();
            _allMembers.Clear();
        }
    }
}
