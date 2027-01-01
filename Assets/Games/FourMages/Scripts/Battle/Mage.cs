using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>One mage: where it stands, what it has typed and how it is doing.</summary>
    public sealed class Mage
    {
        private MageSettings settings;
        private readonly Element[] runes = new Element[RecipeRules.LongestRecipe];
        private Vector2 dodgeDirection;
        private float castingSeconds;
        private float dodgingSeconds;
        private float dodgeWaitSeconds;
        private float safeSeconds;

        public Mage(int slot, bool isHuman, in MageSettings settings, Vector2 position)
        {
            this.settings = settings;
            Slot = slot;
            IsHuman = isHuman;
            Position = position;
            PreviousPosition = position;
            AimPoint = position + Vector2.up;
            Health = settings.Health;
        }

        /// <summary>For the rest of the run. More health also heals by as much.</summary>
        public void Improve(in BoonSettings boon)
        {
            float before = settings.Health;
            settings = BoonRules.Improve(settings, boon);
            Health += IsDown ? 0f : settings.Health - before;
        }

        public int Slot { get; }

        /// <summary>False while the computer plays this mage. It changes when somebody joins or leaves.</summary>
        public bool IsHuman { get; set; }
        public Vector2 Position { get; private set; }
        public Vector2 PreviousPosition { get; private set; }
        public Vector2 AimPoint { get; private set; }
        public float Health { get; private set; }
        public float HealthShare => Health / settings.Health;
        public bool IsDown { get; private set; }
        public float RevivedSeconds { get; private set; }
        public float RevivedShare => RevivedSeconds / settings.ReviveSeconds;
        public bool IsDodging => dodgingSeconds > 0f;
        public bool CanDodge => !IsDown && dodgeWaitSeconds <= 0f;
        public bool IsCasting => castingSeconds > 0f;

        /// <summary>How far the cast is, 0 to 1.</summary>
        public float CastShare => 1f - Mathf.Clamp01(castingSeconds / settings.CastSeconds);
        public bool CanCast => !IsDown && !IsCasting && !IsDodging;

        /// <summary>Stands in steam, so enemies cannot find this mage.</summary>
        public bool IsHidden { get; set; }

        /// <summary>The element this mage says it will use, so that its friends can plan. Empty for a player.</summary>
        public Element? Attuned { get; private set; }

        /// <summary>How many elements are typed, 0 to 3.</summary>
        public int RuneCount { get; private set; }

        public Element RuneAt(int index) => runes[index];

        /// <summary>True when every typed element is this one. Also true when nothing is typed.</summary>
        public bool HasTypedOnly(Element element)
        {
            for (int i = 0; i < RuneCount; i++)
            {
                if (runes[i] != element)
                {
                    return false;
                }
            }
            return true;
        }

        public bool HasTyped(Element element)
        {
            for (int i = 0; i < RuneCount; i++)
            {
                if (runes[i] == element)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A fourth element pushes the first one out, so there is always a way to correct yourself.</summary>
        public void Type(Element element)
        {
            if (IsDown)
            {
                return;
            }
            if (RuneCount == runes.Length)
            {
                for (int i = 1; i < runes.Length; i++)
                {
                    runes[i - 1] = runes[i];
                }
                RuneCount--;
            }
            runes[RuneCount] = element;
            RuneCount++;
        }

        /// <summary>The spell that the typed elements make. False when nothing is typed.</summary>
        public bool TryGetSpell(out SpellRecipe recipe)
        {
            recipe = RuneCount switch
            {
                3 => RecipeRules.Combine(runes[0], runes[1], runes[2]),
                2 => new SpellRecipe(RecipeRules.Combine(runes[0], runes[1]), false),
                1 => new SpellRecipe(RecipeRules.Single(runes[0]), false),
                _ => default
            };
            return RuneCount > 0;
        }

        public void BeginCast()
        {
            RuneCount = 0;
            castingSeconds = settings.CastSeconds;
        }

        /// <summary>Puts the mage somewhere else at once, in a new room.</summary>
        public void Place(Vector2 position)
        {
            Position = position;
            PreviousPosition = position;
            AimPoint = position + Vector2.up;
            dodgingSeconds = 0f;
        }

        public void Move(in MageCommand command, Arena arena, float deltaSeconds)
        {
            PreviousPosition = Position;
            castingSeconds -= deltaSeconds;
            dodgingSeconds -= deltaSeconds;
            dodgeWaitSeconds -= deltaSeconds;
            safeSeconds -= deltaSeconds;
            if (IsDown)
            {
                return;
            }
            AimPoint = command.AimPoint;
            Attuned = command.Attuned;
            Vector2 direction = Vector2.ClampMagnitude(command.Move, 1f);
            if (command.Dodge && CanDodge)
            {
                BeginDodge(direction);
            }
            Vector2 velocity = IsDodging ? dodgeDirection * settings.DodgeSpeed : direction * WalkingSpeed();
            Position = arena.KeepInside(Position + velocity * deltaSeconds, settings.Radius, true);
        }

        public void StandStill() => PreviousPosition = Position;

        /// <summary>True when the hit landed. A dodging mage is never hit, and right after a hit there is a moment to get away.</summary>
        public bool TryHurt(float damage)
        {
            if (IsDown || IsDodging || safeSeconds > 0f)
            {
                return false;
            }
            Health = Mathf.Max(0f, Health - damage);
            safeSeconds = settings.HurtSafeSeconds;
            if (Health <= 0f)
            {
                IsDown = true;
                RuneCount = 0;
                RevivedSeconds = 0f;
            }
            return true;
        }

        public void Heal(float share)
        {
            if (!IsDown)
            {
                Health = Mathf.Min(settings.Health, Health + settings.Health * share);
            }
        }

        /// <summary>Counts up while a friend is near and back down while nobody is. True when the mage gets up.</summary>
        public bool TickRevive(bool hasFriendNear, float deltaSeconds)
        {
            RevivedSeconds = Mathf.Max(0f, RevivedSeconds + (hasFriendNear ? deltaSeconds : -deltaSeconds));
            if (RevivedSeconds < settings.ReviveSeconds)
            {
                return false;
            }
            StandUp(settings.RevivedHealthShare);
            return true;
        }

        public void StandUp(float healthShare)
        {
            IsDown = false;
            RevivedSeconds = 0f;
            Health = settings.Health * healthShare;
        }

        private float WalkingSpeed() => settings.Speed * (IsCasting ? settings.CastSpeedShare : 1f);

        private void BeginDodge(Vector2 direction)
        {
            Vector2 toAim = AimPoint - Position;
            dodgeDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : -toAim.normalized;
            dodgingSeconds = settings.DodgeSeconds;
            dodgeWaitSeconds = settings.DodgeWaitSeconds;
        }
    }
}
