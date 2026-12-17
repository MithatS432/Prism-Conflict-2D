using System.Collections.Generic;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Legions
{
    /// <summary>
    /// Legion wide modifiers such as zone rewards. Applies them to every current member and to members that spawn later.
    /// </summary>
    public static class LegionEffectBoard
    {
        private static readonly Dictionary<LegionDefinition, Dictionary<object, StatModifier[]>> _effects =
            new Dictionary<LegionDefinition, Dictionary<object, StatModifier[]>>();

        /// <summary>
        /// Grants the modifiers to the whole legion. Applying the same source again replaces its modifiers.
        /// </summary>
        public static void Apply(LegionDefinition legion, object source, IReadOnlyList<StatModifier> modifiers)
        {
            if (legion == null || source == null)
                return;

            StatModifier[] copy = Copy(modifiers);

            if (!_effects.TryGetValue(legion, out Dictionary<object, StatModifier[]> sources))
            {
                sources = new Dictionary<object, StatModifier[]>();
                _effects.Add(legion, sources);
            }

            sources[source] = copy;

            IReadOnlyList<ILegionMember> members = LegionRoster.GetMembers(legion);

            for (int i = members.Count - 1; i >= 0; i--)
                members[i].Stats.AddSource(source, copy);
        }

        /// <summary>
        /// Removes a source from the whole legion.
        /// </summary>
        public static void Revoke(LegionDefinition legion, object source)
        {
            if (legion == null || source == null)
                return;

            if (!_effects.TryGetValue(legion, out Dictionary<object, StatModifier[]> sources) || !sources.Remove(source))
                return;

            IReadOnlyList<ILegionMember> members = LegionRoster.GetMembers(legion);

            for (int i = members.Count - 1; i >= 0; i--)
                members[i].Stats.RemoveSource(source);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            _effects.Clear();

            LegionRoster.MemberRegistered -= HandleMemberRegistered;
            LegionRoster.MemberRegistered += HandleMemberRegistered;
            LegionRoster.MemberUnregistered -= HandleMemberUnregistered;
            LegionRoster.MemberUnregistered += HandleMemberUnregistered;
        }

        private static void HandleMemberRegistered(ILegionMember member)
        {
            if (!_effects.TryGetValue(member.Legion, out Dictionary<object, StatModifier[]> sources))
                return;

            foreach (KeyValuePair<object, StatModifier[]> effect in sources)
                member.Stats.AddSource(effect.Key, effect.Value);
        }

        private static void HandleMemberUnregistered(ILegionMember member)
        {
            if (!_effects.TryGetValue(member.Legion, out Dictionary<object, StatModifier[]> sources))
                return;

            foreach (object source in sources.Keys)
                member.Stats.RemoveSource(source);
        }

        private static StatModifier[] Copy(IReadOnlyList<StatModifier> modifiers)
        {
            int count = modifiers?.Count ?? 0;
            StatModifier[] copy = new StatModifier[count];

            for (int i = 0; i < count; i++)
                copy[i] = modifiers[i];

            return copy;
        }
    }
}
