using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Casts the hidden spells that do not fly to one place: a line through everybody, a row of hits, and what
    /// only lives on the floor. Around the mage they go in several directions at once.
    /// </summary>
    public sealed class HiddenCasts
    {
        /// <summary>What moves over the floor starts this far from the mage, metres.</summary>
        private const float StartMetres = 1f;
        private const float FirstHitSeconds = 0.02f;

        private readonly SpellField field;
        private readonly Arena arena;
        private readonly EnemyCrowd crowd;
        private readonly List<BattleEvent> events;

        public HiddenCasts(SpellField field, Arena arena, EnemyCrowd crowd, List<BattleEvent> events)
        {
            this.field = field;
            this.arena = arena;
            this.crowd = crowd;
            this.events = events;
        }

        /// <summary>False for a spell that flies like every other one.</summary>
        public bool TryCast(Mage caster, in SpellSettings spell, bool isAround, float power)
        {
            if (!spell.IsLine && spell.Repeat.step <= 0f && !spell.Roam.isOnlyFloor)
            {
                return false;
            }
            if (isAround && spell.AroundArms == 0)
            {
                Put(caster, spell, caster.Position, Vector2.zero, spell.AroundRadius, power);
                return true;
            }
            int arms = isAround ? spell.AroundArms : 1;
            float share = isAround ? power * spell.ArmShare : power;
            for (int i = 0; i < arms; i++)
            {
                Send(caster, spell, Turned(caster.Facing, 2f * Mathf.PI * i / arms), share, arms);
            }
            return true;
        }

        private void Send(Mage caster, in SpellSettings spell, Vector2 direction, float power, int arms)
        {
            if (spell.IsLine)
            {
                ShootLine(caster, spell, direction, power, arms);
            }
            else if (spell.Repeat.step > 0f)
            {
                HitInARow(caster, spell, direction, power);
            }
            else
            {
                float distance = spell.Roam.followsMage ? 0f
                    : spell.Roam.speed > 0f ? StartMetres : SpellField.DistanceOf(spell, caster.AimPoint - caster.Position);
                float radius = arms > 1 ? spell.AroundRadius : spell.Radius;
                Vector2 place = caster.Position + direction * arena.SpellReachOf(caster.Position, direction, distance);
                Put(caster, spell, place, direction * spell.Roam.speed, radius, power);
            }
        }

        private void Put(Mage caster, in SpellSettings spell, Vector2 place, Vector2 velocity, float radius, float power)
        {
            SpellZone zone = field.MakeZone(spell, caster, place, radius, power);
            zone.Velocity = velocity;
            zone.ArmSeconds = spell.Roam.armSeconds;
            field.Leave(zone);
        }

        /// <summary>Of several lines only the nearest one hits an enemy, or whoever stands close would get all of them.</summary>
        private void ShootLine(Mage caster, in SpellSettings spell, Vector2 direction, float power, int arms)
        {
            float narrowest = arms > 1 ? Mathf.Cos(Mathf.PI / arms) : -1f;
            float length = arena.SpellReachOf(caster.Position, direction, spell.Range);
            for (int i = 0; i < EnemyCrowd.Capacity; i++)
            {
                ref readonly Enemy enemy = ref crowd.Enemies[i];
                Vector2 toEnemy = enemy.Position - caster.Position;
                float along = Mathf.Clamp(Vector2.Dot(toEnemy, direction), 0f, length);
                float reach = spell.Radius + enemy.Radius;
                if (enemy.IsAlive && Vector2.Dot(toEnemy, direction) >= narrowest * toEnemy.magnitude && (toEnemy - direction * along).sqrMagnitude <= reach * reach)
                {
                    crowd.Carry(i, direction * spell.Push);
                    crowd.Hurt(i, spell.Damage * power * caster.DamageShare);
                }
            }
            events.Add(new BattleEvent
            {
                Kind = BattleEventKind.LineShot, Spell = spell.Kind, Slot = caster.Slot, From = caster.Position,
                To = caster.Position + direction * length, Radius = spell.Radius
            });
        }

        private void HitInARow(Mage caster, in SpellSettings spell, Vector2 direction, float power)
        {
            float length = arena.SpellReachOf(caster.Position, direction, spell.Range);
            for (int i = 0; i <= spell.Repeat.count && spell.Repeat.step * (i + 1) <= length; i++)
            {
                field.DropLater(
                    spell.Kind, caster, caster.Position + direction * (spell.Repeat.step * (i + 1)), spell.Radius * (1f + spell.Repeat.growth * i),
                    power, FirstHitSeconds + spell.Repeat.seconds * i, i + 1);
            }
        }

        private static Vector2 Turned(Vector2 direction, float angle)
        {
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }
    }
}
